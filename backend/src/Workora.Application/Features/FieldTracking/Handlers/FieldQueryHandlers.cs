using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Handlers;

/// <summary>Handler for reading field days, the field board and visits.</summary>
public class FieldQueryHandlers :
    IRequestHandler<GetMyFieldDayQuery, ApiResponse<FieldDayDto>>,
    IRequestHandler<GetFieldDayQuery, ApiResponse<FieldDayDto>>,
    IRequestHandler<GetFieldBoardQuery, ApiResponse<FieldBoardDto>>,
    IRequestHandler<GetFieldVisitsQuery, ApiResponse<FieldVisitPageDto>>
{
    private readonly IFieldVisitRepository _visits;
    private readonly IEmployeeRepository _employees;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IFieldActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly ICompanyRepository _companies;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    /// <param name="visits">Field visits and locations.</param>
    /// <param name="employees">Employees.</param>
    /// <param name="self">Finds the signed-in user's employee record.</param>
    /// <param name="actors">Works out what the caller may see.</param>
    /// <param name="tenant">The active company and the companies the caller may use.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="companies">Companies, for the names on the board.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    public FieldQueryHandlers(IFieldVisitRepository visits, IEmployeeRepository employees, ISelfServiceEmployeeResolver self,
        IFieldActorResolver actors, ITenantContext tenant, IDateTimeProvider clock, ICompanyRepository companies, IEntityIdResolver ids)
    {
        _ids = ids;
        _companies = companies;
        _visits = visits;
        _employees = employees;
        _self = self;
        _actors = actors;
        _tenant = tenant;
        _clock = clock;
    }

    private async Task<FieldDayDto> DayAsync(Employee employee, DateOnly? date, CancellationToken cancellationToken)
    {
        var day = date ?? FieldDay.Today(_clock.UtcNow);
        var (from, to) = FieldDay.Bounds(day);
        var visits = await _visits.GetVisitsAsync(employee.CompanyId, null, employee.Id, from, to, cancellationToken);
        var pings = await _visits.GetPingsAsync(employee.CompanyId, null, employee.Id, from, to, cancellationToken);
        var open = await _visits.GetOpenVisitAsync(employee.Id, cancellationToken);
        return FieldDayBuilder.Day(day, employee, visits, pings, open);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldDayDto>> Handle(GetMyFieldDayQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        return employee == null
            ? ApiResponse<FieldDayDto>.Fail(error!)
            : ApiResponse<FieldDayDto>.Success(await DayAsync(employee, request.Date, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldDayDto>> Handle(GetFieldDayQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employees.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null || !_tenant.AllowedCompanyIds.Contains(employee.CompanyId))
            return ApiResponse<FieldDayDto>.Fail(FieldTrackingMessages.EmployeeNotFound);

        // A person of another company the caller may use (opened from the all-companies board, FR-27.4) is judged in that company.
        var actor = employee.CompanyId == _tenant.ResolveCompanyId()
            ? await _actors.ResolveAsync(cancellationToken)
            : (await _actors.ResolveForCompaniesAsync(new[] { employee.CompanyId }, cancellationToken))[employee.CompanyId];
        if (!actor.CanSee(employee)) return ApiResponse<FieldDayDto>.Fail(FieldTrackingMessages.ActionNotAllowed);
        return ApiResponse<FieldDayDto>.Success(await DayAsync(employee, request.Date, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldBoardDto>> Handle(GetFieldBoardQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<FieldBoardScope> scopes;
        bool canManage;
        if (request.AllCompanies)
        {
            // FR-27.4: every company the caller may use (never another tenant's), each by the same rule as the active company.
            var actors = await _actors.ResolveForCompaniesAsync(_tenant.AllowedCompanyIds, cancellationToken);
            scopes = FieldBoardScope.For(actors);
            canManage = actors.Values.Any(a => a.CanManage);
        }
        else
        {
            var actor = await _actors.ResolveAsync(cancellationToken);
            var (allowed, managerId) = actor.ListScope();
            scopes = allowed ? new[] { new FieldBoardScope(_tenant.ResolveCompanyId() ?? -1, managerId) } : Array.Empty<FieldBoardScope>();
            canManage = actor.CanManage;
        }

        if (scopes.Count == 0) return ApiResponse<FieldBoardDto>.Fail(FieldTrackingMessages.ActionNotAllowed);

        var now = _clock.UtcNow;
        var today = FieldDay.Today(now);
        var day = request.Date ?? today;
        var (from, to) = FieldDay.Bounds(day);
        var visits = new List<FieldVisit>();
        var pings = new List<FieldGpsPing>();
        foreach (var scope in scopes)
        {
            visits.AddRange(await _visits.GetVisitsAsync(scope.CompanyId, scope.ManagerId, null, from, to, cancellationToken));
            pings.AddRange(await _visits.GetPingsAsync(scope.CompanyId, scope.ManagerId, null, from, to, cancellationToken));
        }

        var shown = scopes.Select(s => s.CompanyId).ToHashSet();
        var companies = (await _companies.GetAllCompaniesAsync(cancellationToken)).Where(c => shown.Contains(c.Id)).ToDictionary(c => c.Id);
        return ApiResponse<FieldBoardDto>.Success(FieldDayBuilder.Board(day, visits, pings, now, day == today, canManage, companies));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldVisitPageDto>> Handle(GetFieldVisitsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var (allowed, managerId) = actor.ListScope();
        if (!allowed) return ApiResponse<FieldVisitPageDto>.Fail(FieldTrackingMessages.ActionNotAllowed);

        var (from, to) = FieldDay.Bounds(request.From, request.To);
        var (items, total, km) = await _visits.GetVisitsPagedAsync(_tenant.ResolveCompanyId() ?? -1, managerId, await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken), from, to,
            request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<FieldVisitPageDto>.Success(new FieldVisitPageDto(items.Select(FieldVisitDto.From).ToList(), total, request.PageNumber,
            request.PageSize, km));
    }
}
