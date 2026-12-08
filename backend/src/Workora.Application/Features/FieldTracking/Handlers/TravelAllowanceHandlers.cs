using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Export;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Handlers;

/// <summary>
/// Handler for travel allowance (FR-27.3): the monthly report for HR and managers, its Excel file, the employee's own month and their
/// claim. The claim is an ordinary expense claim (category Travel), so it is approved and paid like any other.
/// </summary>
public class TravelAllowanceHandlers :
    IRequestHandler<GetTravelAllowanceReportQuery, ApiResponse<TravelAllowanceReportDto>>,
    IRequestHandler<ExportTravelAllowanceQuery, ApiResponse<TravelAllowanceFile>>,
    IRequestHandler<GetMyTravelAllowanceQuery, ApiResponse<MyTravelAllowanceDto>>,
    IRequestHandler<ClaimMyTravelAllowanceCommand, ApiResponse<MyTravelAllowanceDto>>
{
    private readonly IFieldVisitRepository _visits;
    private readonly IExpenseClaimRepository _claims;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IFieldActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly ICompanySettings _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TravelAllowanceHandlers(IFieldVisitRepository visits, IExpenseClaimRepository claims, ISelfServiceEmployeeResolver self,
        IFieldActorResolver actors, ITenantContext tenant, ICompanySettings settings, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    {
        _visits = visits;
        _claims = claims;
        _self = self;
        _actors = actors;
        _tenant = tenant;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TravelAllowanceReportDto>> Handle(GetTravelAllowanceReportQuery request, CancellationToken cancellationToken)
    {
        var (report, error) = await ReportAsync(request.Year, request.Month, cancellationToken);
        return report == null ? ApiResponse<TravelAllowanceReportDto>.Fail(error!) : ApiResponse<TravelAllowanceReportDto>.Success(report);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TravelAllowanceFile>> Handle(ExportTravelAllowanceQuery request, CancellationToken cancellationToken)
    {
        var (report, error) = await ReportAsync(request.Year, request.Month, cancellationToken);
        if (report == null) return ApiResponse<TravelAllowanceFile>.Fail(error!);

        var rows = report.Rows.Select(r => (IReadOnlyList<object?>)new object?[]
        {
            r.EmployeeCode, r.EmployeeName, r.Visits, r.Km, report.RatePerKm, r.Amount,
            r.Claim == null ? FieldTrackingMessages.TravelNotClaimed : TravelAllowance.ClaimLabel(r.Claim.Status), r.Claim?.Amount
        }).ToList();
        rows.Add(new object?[] { null, FieldTrackingMessages.TravelTotal, report.Rows.Sum(r => r.Visits), report.TotalKm, null, report.TotalAmount, null, null });
        var sheet = new XlsxSheet(TravelAllowance.Label(TravelAllowance.MonthOf(report.Year, report.Month)),
            new[] { "Code", "Employee", "Visits", "Km", "Rate per km", "Allowance", "Claim", "Claimed" }, rows);
        var name = $"travel-allowance-{report.Year}-{report.Month:D2}.xlsx";
        return ApiResponse<TravelAllowanceFile>.Success(new TravelAllowanceFile(XlsxWriter.Write(new[] { sheet }), name, XlsxWriter.ContentType));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyTravelAllowanceDto>> Handle(GetMyTravelAllowanceQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null) return ApiResponse<MyTravelAllowanceDto>.Fail(error!);
        return ApiResponse<MyTravelAllowanceDto>.Success(await MineAsync(employee, TravelAllowance.MonthOf(request.Year, request.Month), cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyTravelAllowanceDto>> Handle(ClaimMyTravelAllowanceCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null) return ApiResponse<MyTravelAllowanceDto>.Fail(error!);

        var month = TravelAllowance.MonthOf(request.Year, request.Month);
        var mine = await MineAsync(employee, month, cancellationToken);
        if (!mine.CanClaim) return ApiResponse<MyTravelAllowanceDto>.Fail(mine.WhyNot!);
        if (TravelAllowance.Range(month).To < employee.HireDate) return ApiResponse<MyTravelAllowanceDto>.Fail(FieldTrackingMessages.TravelBeforeJoining);

        var maxClaim = await _settings.GetAsync(employee.CompanyId, CompanySettingCatalog.ExpenseMaxClaim, cancellationToken);
        if (mine.Amount > maxClaim)
        {
            return ApiResponse<MyTravelAllowanceDto>.Fail(string.Format(ExpenseMessages.SingleClaimCanBeAtMostFormat, CompanySettingCatalog.Amount(maxClaim)));
        }

        var claim = ExpenseClaim.CreateTravelAllowance(employee.CompanyId, employee.Id, month, mine.Km, mine.RatePerKm, mine.Amount,
            TravelAllowance.Description(month, mine.Km, mine.Visits, mine.RatePerKm));
        await _claims.AddAsync(claim, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<MyTravelAllowanceDto>.Success(await MineAsync(employee, month, cancellationToken), FieldTrackingMessages.TravelClaimed);
    }

    private async Task<MyTravelAllowanceDto> MineAsync(Employee employee, DateOnly month, CancellationToken cancellationToken)
    {
        var rate = await _settings.GetAsync(employee.CompanyId, CompanySettingCatalog.TravelRatePerKm, cancellationToken);
        var (from, to) = FieldDay.Bounds(TravelAllowance.Range(month).From, TravelAllowance.Range(month).To);
        var visits = await _visits.GetVisitsAsync(employee.CompanyId, null, employee.Id, from, to, cancellationToken);
        var km = TravelAllowance.Km(visits);
        var claim = TravelAllowance.Standing(await _claims.GetTravelClaimsAsync(employee.CompanyId, month, new[] { employee.Id }, cancellationToken));
        var standing = claim is { Status: not ExpenseStatus.Rejected } ? claim : null;
        var whyNot = TravelAllowance.WhyNot(month, FieldDay.Today(_clock.UtcNow), rate, km, standing);
        return new MyTravelAllowanceDto(month.Year, month.Month, rate, visits.Count, km, TravelAllowance.Amount(km, rate), TravelClaimDto.From(claim),
            whyNot == null, whyNot);
    }

    private async Task<(TravelAllowanceReportDto? Report, string? Error)> ReportAsync(int year, int monthNumber, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var (allowed, managerId) = actor.ListScope();
        if (!allowed) return (null, FieldTrackingMessages.ActionNotAllowed);

        var companyId = _tenant.ResolveCompanyId() ?? -1;
        var month = TravelAllowance.MonthOf(year, monthNumber);
        var rate = await _settings.GetAsync(companyId, CompanySettingCatalog.TravelRatePerKm, cancellationToken);
        var (from, to) = FieldDay.Bounds(TravelAllowance.Range(month).From, TravelAllowance.Range(month).To);
        var visits = await _visits.GetVisitsAsync(companyId, managerId, null, from, to, cancellationToken);
        var people = visits.GroupBy(v => v.EmployeeId).ToList();
        var claims = (await _claims.GetTravelClaimsAsync(companyId, month, people.Select(g => g.Key).ToList(), cancellationToken))
            .GroupBy(c => c.EmployeeId).ToDictionary(g => g.Key, g => TravelAllowance.Standing(g));

        var rows = people.Select(g =>
            {
                var e = g.First().Employee;
                var km = TravelAllowance.Km(g);
                claims.TryGetValue(g.Key, out var claim);
                return new TravelAllowanceRowDto(e.Id, e.EmployeeCode, $"{e.FirstName} {e.LastName}".Trim(), g.Count(), km, TravelAllowance.Amount(km, rate),
                    TravelClaimDto.From(claim));
            })
            .OrderBy(r => r.EmployeeName, StringComparer.OrdinalIgnoreCase).ToList();
        return (new TravelAllowanceReportDto(year, monthNumber, rate, rows, rows.Sum(r => r.Km), rows.Sum(r => r.Amount)), null);
    }
}
