using System.Globalization;
using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Export;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Reports.Common;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Reports.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Handlers;

/// <summary>Handler for the standard reports and their Excel files (FR-36.2, FR-36.3).</summary>
public class ReportQueryHandlers :
    IRequestHandler<GetReportOptionsQuery, ApiResponse<ReportOptionsDto>>,
    IRequestHandler<GetHeadcountReportQuery, ApiResponse<HeadcountReportDto>>,
    IRequestHandler<GetAttritionReportQuery, ApiResponse<AttritionReportDto>>,
    IRequestHandler<GetLeaveReportQuery, ApiResponse<LeaveReportDto>>,
    IRequestHandler<GetAttendanceReportQuery, ApiResponse<AttendanceReportDto>>,
    IRequestHandler<GetPayrollReportQuery, ApiResponse<PayrollReportDto>>,
    IRequestHandler<ExportReportQuery, ApiResponse<ReportFile>>
{
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);

    private readonly IReportRepository _reports;
    private readonly IReportActorResolver _actors;
    private readonly IReportScopeResolver _scopes;
    private readonly IDateTimeProvider _clock;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReportQueryHandlers(IReportRepository reports, IReportActorResolver actors, IReportScopeResolver scopes, IDateTimeProvider clock, ITenantContext tenant)
    {
        _reports = reports;
        _actors = actors;
        _scopes = scopes;
        _clock = clock;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(Ist).DateTime);

    /// <inheritdoc />
    public async Task<ApiResponse<ReportOptionsDto>> Handle(GetReportOptionsQuery request, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(false, cancellationToken);
        if (access.Scope == null) return ApiResponse<ReportOptionsDto>.Fail(access.Error!);
        var actor = access.Scope.Actor;
        return ApiResponse<ReportOptionsDto>.Success(new ReportOptionsDto(actor.TeamOnly, actor.CanSeePayroll && actor.CompanyWide, actor.CanExport,
            _scopes.CanCombine(actor), access.Scope.Label));
    }

    /// <inheritdoc />
    public Task<ApiResponse<HeadcountReportDto>> Handle(GetHeadcountReportQuery request, CancellationToken cancellationToken) =>
        HeadcountAsync(request.AllCompanies, cancellationToken);

    /// <inheritdoc />
    public Task<ApiResponse<AttritionReportDto>> Handle(GetAttritionReportQuery request, CancellationToken cancellationToken) =>
        AttritionAsync(request.Year, request.AllCompanies, cancellationToken);

    /// <inheritdoc />
    public Task<ApiResponse<LeaveReportDto>> Handle(GetLeaveReportQuery request, CancellationToken cancellationToken) =>
        LeaveAsync(request.Year, request.AllCompanies, cancellationToken);

    /// <inheritdoc />
    public Task<ApiResponse<AttendanceReportDto>> Handle(GetAttendanceReportQuery request, CancellationToken cancellationToken) =>
        AttendanceAsync(request.Year, request.Month, request.AllCompanies, cancellationToken);

    /// <inheritdoc />
    public Task<ApiResponse<PayrollReportDto>> Handle(GetPayrollReportQuery request, CancellationToken cancellationToken) =>
        PayrollAsync(request.Months, request.AllCompanies, cancellationToken);

    /// <inheritdoc />
    public async Task<ApiResponse<ReportFile>> Handle(ExportReportQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (!actor.CanExport) return ApiResponse<ReportFile>.Fail(ReportMessages.ActionNotAllowed);

        var at = _clock.UtcNow.ToOffset(Ist);
        return request.Kind switch
        {
            ReportKind.Headcount => File(await HeadcountAsync(request.AllCompanies, cancellationToken), ReportColumns.HeadcountTitle, ReportSheets.Headcount, at),
            ReportKind.Attrition => File(await AttritionAsync(request.Year, request.AllCompanies, cancellationToken), ReportColumns.AttritionTitle, ReportSheets.Attrition, at),
            ReportKind.Leave => File(await LeaveAsync(request.Year, request.AllCompanies, cancellationToken), ReportColumns.LeaveTitle, ReportSheets.Leave, at),
            ReportKind.Attendance => File(await AttendanceAsync(request.Year, request.Month, request.AllCompanies, cancellationToken), ReportColumns.AttendanceTitle,
                ReportSheets.Attendance, at),
            ReportKind.Payroll => File(await PayrollAsync(request.Months, request.AllCompanies, cancellationToken), ReportColumns.PayrollTitle, ReportSheets.Payroll, at),
            _ => ApiResponse<ReportFile>.Fail(ReportMessages.ChooseReport)
        };
    }

    private static ApiResponse<ReportFile> File<T>(ApiResponse<T> report, string title, Func<T, DateTimeOffset, IReadOnlyList<XlsxSheet>> sheets, DateTimeOffset at)
    {
        if (!report.IsSuccess || report.Data == null) return ApiResponse<ReportFile>.Fail(report.Message ?? ReportMessages.ActionNotAllowed, report.Errors, report.ErrorCode);
        var name = string.Format(ReportColumns.FileNameFormat, title.Replace(' ', '_'), at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        return ApiResponse<ReportFile>.Success(new ReportFile(XlsxWriter.Write(sheets(report.Data, at)), name, XlsxWriter.ContentType));
    }

    private async Task<ApiResponse<HeadcountReportDto>> HeadcountAsync(bool allCompanies, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(allCompanies, cancellationToken);
        if (access.Scope is not { } scope) return ApiResponse<HeadcountReportDto>.Fail(access.Error!);
        var people = await _reports.GetPeopleAsync(scope.CompanyIds, scope.ManagerId, cancellationToken);
        return ApiResponse<HeadcountReportDto>.Success(ReportCalculator.Headcount(scope, people, Today, Ist));
    }

    private async Task<ApiResponse<AttritionReportDto>> AttritionAsync(int? year, bool allCompanies, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(allCompanies, cancellationToken);
        if (access.Scope is not { } scope) return ApiResponse<AttritionReportDto>.Fail(access.Error!);
        var people = await _reports.GetPeopleAsync(scope.CompanyIds, scope.ManagerId, cancellationToken);
        var today = Today;
        return ApiResponse<AttritionReportDto>.Success(
            ReportCalculator.Attrition(scope, people, year ?? today.Year, today, Ist, showReasons: _tenant.CanViewSensitiveData));
    }

    private async Task<ApiResponse<LeaveReportDto>> LeaveAsync(int? year, bool allCompanies, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(allCompanies, cancellationToken);
        if (access.Scope is not { } scope) return ApiResponse<LeaveReportDto>.Fail(access.Error!);
        var y = year ?? Today.Year;
        var requests = await _reports.GetLeaveAsync(scope.CompanyIds, scope.ManagerId, y, cancellationToken);
        var allocations = await _reports.GetLeaveAllocationsAsync(scope.CompanyIds, scope.ManagerId, y, cancellationToken);
        return ApiResponse<LeaveReportDto>.Success(ReportCalculator.Leave(scope, requests, allocations, y));
    }

    private async Task<ApiResponse<AttendanceReportDto>> AttendanceAsync(int? year, int? month, bool allCompanies, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(allCompanies, cancellationToken);
        if (access.Scope is not { } scope) return ApiResponse<AttendanceReportDto>.Fail(access.Error!);
        var today = Today;
        var y = year ?? today.Year;
        var m = month ?? today.Month;
        var from = new DateOnly(y, m, 1);
        var rows = await _reports.GetAttendanceAsync(scope.CompanyIds, scope.ManagerId, from, from.AddMonths(1).AddDays(-1), cancellationToken);
        return ApiResponse<AttendanceReportDto>.Success(ReportCalculator.Attendance(scope, rows, y, m));
    }

    private async Task<ApiResponse<PayrollReportDto>> PayrollAsync(int? months, bool allCompanies, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(allCompanies, cancellationToken);
        if (access.Scope is not { } scope) return ApiResponse<PayrollReportDto>.Fail(access.Error!);
        // A manager's team view never shows pay, even with payroll access.
        if (!scope.Actor.CanSeePayroll || scope.ManagerId.HasValue) return ApiResponse<PayrollReportDto>.Fail(ReportMessages.PayrollNotAllowed);
        // MT-P-03: payroll figures are not shown in support mode without superadmin.tenant.sensitive.
        if (!_tenant.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted, ReportMessages.PayrollNotAvailableInSupport);
        }

        var n = months ?? ReportLimits.DefaultPayrollMonths;
        var first = new DateOnly(Today.Year, Today.Month, 1).AddMonths(-(n - 1));
        var rows = await _reports.GetPayrollAsync(scope.CompanyIds, first.Year, first.Month, cancellationToken);
        return ApiResponse<PayrollReportDto>.Success(ReportCalculator.Payroll(scope, rows, n));
    }
}
