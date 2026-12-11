using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.FinancialYears.Commands;
using Workora.Application.Features.FinancialYears.Common;
using Workora.Application.Features.FinancialYears.DTOs;
using Workora.Application.Features.FinancialYears.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FinancialYears.Handlers;

/// <summary>
/// Handler for the active company's financial years. The company is always the active one, never taken from the request.
/// A change of the current year saves the old one first, so that the database never holds two current years.
/// </summary>
public class FinancialYearHandlers :
    IRequestHandler<GetFinancialYearsQuery, ApiResponse<FinancialYearListDto>>,
    IRequestHandler<GetCurrentFinancialYearQuery, ApiResponse<CurrentFinancialYearDto>>,
    IRequestHandler<CreateFinancialYearCommand, ApiResponse<FinancialYearDto>>,
    IRequestHandler<UpdateFinancialYearCommand, ApiResponse<FinancialYearDto>>,
    IRequestHandler<MakeFinancialYearCurrentCommand, ApiResponse<FinancialYearDto>>,
    IRequestHandler<CloseFinancialYearCommand, ApiResponse<FinancialYearDto>>,
    IRequestHandler<ReopenFinancialYearCommand, ApiResponse<FinancialYearDto>>,
    IRequestHandler<DeleteFinancialYearCommand, ApiResponse<bool>>
{
    private readonly IFinancialYearRepository _years;
    private readonly ICompanyRepository _companies;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IPayrollRepository _payroll;

    /// <summary>Initializes a new instance of the handler.</summary>
    public FinancialYearHandlers(IFinancialYearRepository years, ICompanyRepository companies, IUnitOfWork unitOfWork, ITenantContext tenant,
        ICurrentUserService currentUser, IDateTimeProvider clock, IPayrollRepository payroll)
    {
        _payroll = payroll;
        _years = years;
        _companies = companies;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
        _currentUser = currentUser;
        _clock = clock;
    }

    private DateOnly Today => FinancialYearRules.Today(_clock.UtcNow);

    /// <summary>The active company, or null when there is none (no organization, or no company to use).</summary>
    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private bool CanManage => _currentUser.HasPermission(PolicyNames.FinancialYears.Manage);

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private FinancialYearDto Dto(FinancialYear y, IReadOnlyCollection<FinancialYear> all) => FinancialYearDto.From(y, all, Today, CanManage);

    /// <summary>The company's years and the one asked for; a year of another company is not found.</summary>
    private async Task<(List<FinancialYear> All, FinancialYear? Year, string? Error)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return (new(), null, FinancialYearMessages.NoCompany);
        var all = await _years.GetForCompanyAsync(companyId.Value, cancellationToken);
        var year = all.FirstOrDefault(y => y.Uuid == id);
        return (all, year, year == null ? FinancialYearMessages.NotFound : null);
    }

    /// <summary>Checks the dates, overlaps and the name against the company's other years; null when they may be saved.</summary>
    private static ApiResponse<FinancialYearDto>? Check(IReadOnlyCollection<FinancialYear> all, string name, DateOnly start, DateOnly end, int? excludeId)
    {
        var dates = FinancialYearRules.CheckDates(start, end);
        if (dates != null) return FieldFail<FinancialYearDto>("endDate", dates);
        var overlap = FinancialYearRules.Overlap(all, start, end, excludeId);
        if (overlap != null) return FieldFail<FinancialYearDto>("startDate", string.Format(FinancialYearMessages.OverlapFormat, overlap.Name));
        var same = FinancialYearRules.SameName(all, name, excludeId);
        return same == null ? null : FieldFail<FinancialYearDto>("name", string.Format(FinancialYearMessages.NameTakenFormat, same.Name));
    }

    private static string NameOf(string? name, DateOnly start, DateOnly end) =>
        string.IsNullOrWhiteSpace(name) ? FinancialYearRules.DefaultName(start, end) : name.Trim();

    /// <summary>Makes the year current: the old current year is saved first, then this one.</summary>
    private async Task MakeCurrentAsync(IEnumerable<FinancialYear> all, FinancialYear year, CancellationToken cancellationToken)
    {
        foreach (var other in all.Where(y => y.IsCurrent && y.Id != year.Id)) other.UnsetCurrent();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        year.SetAsCurrent();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FinancialYearListDto>> Handle(GetFinancialYearsQuery request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<FinancialYearListDto>.Fail(FinancialYearMessages.NoCompany);
        var all = await _years.GetForCompanyAsync(companyId.Value, cancellationToken);
        var company = await _companies.GetByIdAsync(companyId.Value, cancellationToken);
        var startMonth = company?.FiscalYearStartMonth ?? 4;
        var (start, end) = FinancialYearRules.Suggested(all, startMonth, Today);
        var items = all.OrderByDescending(y => y.StartDate).Select(y => Dto(y, all)).ToList();
        return ApiResponse<FinancialYearListDto>.Success(new FinancialYearListDto(items, items.FirstOrDefault(i => i.IsCurrent),
            new SuggestedFinancialYearDto(FinancialYearRules.DefaultName(start, end), start, end), startMonth, CanManage));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CurrentFinancialYearDto>> Handle(GetCurrentFinancialYearQuery request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<CurrentFinancialYearDto>.Fail(FinancialYearMessages.NoCompany);
        var all = await _years.GetForCompanyAsync(companyId.Value, cancellationToken);
        var current = all.FirstOrDefault(y => y.IsCurrent);
        var today = Today;
        var containing = all.FirstOrDefault(y => y.StartDate <= today && today <= y.EndDate);
        return ApiResponse<CurrentFinancialYearDto>.Success(new CurrentFinancialYearDto(current == null ? null : Dto(current, all),
            containing == null ? null : Dto(containing, all)));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FinancialYearDto>> Handle(CreateFinancialYearCommand request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<FinancialYearDto>.Fail(FinancialYearMessages.NoCompany);
        var all = await _years.GetForCompanyAsync(companyId.Value, cancellationToken);
        var name = NameOf(request.Name, request.StartDate, request.EndDate);
        var problem = Check(all, name, request.StartDate, request.EndDate, null);
        if (problem != null) return problem;

        var year = FinancialYear.Create(companyId.Value, name, request.StartDate, request.EndDate);
        var becomesCurrent = request.MakeCurrent || !all.Any(y => y.IsCurrent);
        await _years.AddAsync(year, cancellationToken);
        all.Add(year);
        if (becomesCurrent) await MakeCurrentAsync(all, year, cancellationToken);
        else await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<FinancialYearDto>.Success(Dto(year, all), FinancialYearMessages.Created);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FinancialYearDto>> Handle(UpdateFinancialYearCommand request, CancellationToken cancellationToken)
    {
        var (all, year, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<FinancialYearDto>.Fail(error);
        if (year!.IsClosed) return ApiResponse<FinancialYearDto>.Fail(FinancialYearMessages.IsClosed);
        var name = NameOf(request.Name, request.StartDate, request.EndDate);
        var problem = Check(all, name, request.StartDate, request.EndDate, year.Id);
        if (problem != null) return problem;

        year.Update(name, request.StartDate, request.EndDate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<FinancialYearDto>.Success(Dto(year, all), FinancialYearMessages.Updated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FinancialYearDto>> Handle(MakeFinancialYearCurrentCommand request, CancellationToken cancellationToken)
    {
        var (all, year, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<FinancialYearDto>.Fail(error);
        if (year!.IsClosed) return ApiResponse<FinancialYearDto>.Fail(FinancialYearMessages.IsClosed);
        if (!year.IsCurrent) await MakeCurrentAsync(all, year, cancellationToken);
        return ApiResponse<FinancialYearDto>.Success(Dto(year, all), FinancialYearMessages.MadeCurrent);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FinancialYearDto>> Handle(CloseFinancialYearCommand request, CancellationToken cancellationToken)
    {
        var (all, year, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<FinancialYearDto>.Fail(error);
        var problem = FinancialYearRules.CloseProblem(all, year!, Today);
        if (problem != null) return ApiResponse<FinancialYearDto>.Fail(problem);

        // Payroll in the year must be approved, paid or cancelled first; a closed year's payroll cannot change.
        var waiting = new List<PayrollRun>();
        foreach (var status in new[] { PayrollStatus.Draft, PayrollStatus.Calculated })
            waiting.AddRange(await _payroll.GetPagedRunsAsync(1, 1000, year!.CompanyId, status, cancellationToken));
        var first = waiting.Where(r => FinancialYearRules.Contains(year!, r.PeriodYear, r.PeriodMonth))
            .OrderBy(r => r.PeriodYear).ThenBy(r => r.PeriodMonth).FirstOrDefault();
        if (first != null)
            return ApiResponse<FinancialYearDto>.Fail(string.Format(FinancialYearMessages.PayrollWaitingFormat, new DateOnly(first.PeriodYear, first.PeriodMonth, 1)));

        var next = year!.IsCurrent ? FinancialYearRules.Next(all, year) : null;
        year.Close();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (next != null)
        {
            next.SetAsCurrent();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return ApiResponse<FinancialYearDto>.Success(Dto(year, all), FinancialYearMessages.ClosedOk);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FinancialYearDto>> Handle(ReopenFinancialYearCommand request, CancellationToken cancellationToken)
    {
        var (all, year, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<FinancialYearDto>.Fail(error);
        var problem = FinancialYearRules.ReopenProblem(all, year!);
        if (problem != null) return ApiResponse<FinancialYearDto>.Fail(problem);

        year!.Reopen();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<FinancialYearDto>.Success(Dto(year, all), FinancialYearMessages.Reopened);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteFinancialYearCommand request, CancellationToken cancellationToken)
    {
        var (_, year, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<bool>.Fail(error);
        var problem = FinancialYearRules.DeleteProblem(year!);
        if (problem != null) return ApiResponse<bool>.Fail(problem);

        _years.Remove(year!);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, FinancialYearMessages.Deleted);
    }
}
