using System.Globalization;
using System.Text.Json;
using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Export;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Reports.Builder;
using Workora.Application.Features.Reports.Common;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Reports.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;
using M = Workora.Shared.Constants.Messages.ReportBuilderMessages;

namespace Workora.Application.Features.Reports.Handlers;

/// <summary>Handler for the report builder (FR-36.3): options, running, Excel files and saved reports.</summary>
public class ReportBuilderHandlers :
    IRequestHandler<GetReportBuilderOptionsQuery, ApiResponse<ReportBuilderOptionsDto>>,
    IRequestHandler<RunReportQuery, ApiResponse<ReportBuilderResultDto>>,
    IRequestHandler<ExportBuiltReportQuery, ApiResponse<ReportFile>>,
    IRequestHandler<SaveReportCommand, ApiResponse<SavedReportDto>>,
    IRequestHandler<DeleteSavedReportCommand, ApiResponse<bool>>
{
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IReportRepository _reports;
    private readonly ISavedReportRepository _saved;
    private readonly IReportScopeResolver _scopes;
    private readonly IReportActorResolver _actors;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReportBuilderHandlers(IReportRepository reports, ISavedReportRepository saved, IReportScopeResolver scopes, IReportActorResolver actors,
        ICurrentUserService currentUser, IUserRepository users, ITenantContext tenant, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _reports = reports;
        _saved = saved;
        _scopes = scopes;
        _actors = actors;
        _currentUser = currentUser;
        _users = users;
        _tenant = tenant;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(Ist).DateTime);

    // Payslips and overtime pay: payroll access for the whole company, outside support mode without sensitive-data access.
    private bool Payroll(ReportScope scope) => scope.Actor.CanSeePayroll && !scope.ManagerId.HasValue && _tenant.CanViewSensitiveData;

    private async Task<int?> UserIdAsync(CancellationToken cancellationToken) =>
        _currentUser.UserId is { } uuid ? (await _users.GetByUuidAsync(uuid, cancellationToken))?.Id : null;

    private static ApiResponse<T> Invalid<T>(List<FieldError> errors) => ApiResponse<T>.Fail(errors[0].Message, errors);

    private static ReportDefinitionDto? Read(string json)
    {
        try { return JsonSerializer.Deserialize<ReportDefinitionDto>(json, Json); }
        catch (JsonException) { return null; }
    }

    private static SavedReportDto ToDto(SavedReport r, string ownerName, int userId, ReportDefinitionDto definition) =>
        new(r.Uuid, r.Name, r.IsShared, r.OwnerUserId == userId, ownerName, r.UpdatedAt ?? r.CreatedAt, definition);

    /// <inheritdoc />
    public async Task<ApiResponse<ReportBuilderOptionsDto>> Handle(GetReportBuilderOptionsQuery request, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(false, cancellationToken);
        if (access.Scope is not { } scope) return ApiResponse<ReportBuilderOptionsDto>.Fail(access.Error!);
        var payroll = Payroll(scope);
        var datasets = ReportBuilderCatalog.All.Where(d => payroll || !d.NeedsPayroll)
            .Select(d => new ReportDatasetDto(d.Key, d.Label, d.Description, d.HasDates,
                ReportBuilderEngine.Usable(d, payroll).Select(c => new ReportColumnDto(c.Key, c.Label, ReportBuilderEngine.TypeName(c.Type), c.IsDefault)).ToList()))
            .ToList();

        var saved = new List<SavedReportDto>();
        var companyId = _tenant.ResolveCompanyId();
        var userId = await UserIdAsync(cancellationToken);
        if (companyId is { } cid && userId is { } uid)
        {
            foreach (var (report, owner) in await _saved.GetVisibleAsync(cid, uid, cancellationToken))
            {
                if (Read(report.Definition) is { } definition) saved.Add(ToDto(report, owner, uid, definition));
            }
        }

        return ApiResponse<ReportBuilderOptionsDto>.Success(new ReportBuilderOptionsDto(datasets, saved, scope.Actor.CanExport, _scopes.CanCombine(scope.Actor),
            scope.Actor.TeamOnly, scope.Label, ReportBuilderLimits.PreviewRows, ReportBuilderLimits.MaxRows, ReportBuilderLimits.MaxDays), M.OptionsListed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ReportBuilderResultDto>> Handle(RunReportQuery request, CancellationToken cancellationToken)
    {
        var (built, scope, _, failure) = await BuildAsync(request.Definition, request.AllCompanies, cancellationToken);
        if (built == null) return ApiResponse<ReportBuilderResultDto>.Fail(failure!.Message ?? M.CheckReport, failure.Errors, failure.ErrorCode);
        var columns = built.Columns.Select(c => new ReportColumnDto(c.Key, c.Label, ReportBuilderEngine.TypeName(c.Type))).ToList();
        var rows = built.Rows.Take(ReportBuilderLimits.PreviewRows).Select(r => (IReadOnlyList<object?>)r).ToList();
        return ApiResponse<ReportBuilderResultDto>.Success(new ReportBuilderResultDto(columns, rows, built.Rows.Count, scope!.Label), M.Ran);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ReportFile>> Handle(ExportBuiltReportQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (!actor.CanExport) return ApiResponse<ReportFile>.Fail(ReportMessages.ActionNotAllowed);
        var (built, scope, definition, failure) = await BuildAsync(request.Definition, request.AllCompanies, cancellationToken);
        if (built == null) return ApiResponse<ReportFile>.Fail(failure!.Message ?? M.CheckReport, failure.Errors, failure.ErrorCode);

        var dataset = ReportBuilderCatalog.Find(definition!.Dataset)!;
        var at = _clock.UtcNow.ToOffset(Ist);
        var title = string.IsNullOrWhiteSpace(request.Name) ? dataset.Label : request.Name.Trim();
        var period = definition.From is { } from && definition.To is { } to
            ? $"{from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} – {to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"
            : M.None;
        var groupedBy = definition.GroupBy == null ? M.None : dataset.Column(definition.GroupBy)?.Label ?? definition.GroupBy;
        var summary = new XlsxSheet(ReportColumns.Summary, new[] { ReportColumns.Figure, ReportColumns.Value }, new List<IReadOnlyList<object?>>
        {
            new object?[] { M.Report, title },
            new object?[] { M.Data, dataset.Label },
            new object?[] { ReportColumns.Scope, scope!.Label },
            new object?[] { M.Period, period },
            new object?[] { M.Filters, ReportBuilderEngine.Describe(definition, dataset) },
            new object?[] { M.GroupedBy, groupedBy },
            new object?[] { M.Rows, built.Rows.Count },
            new object?[] { ReportColumns.Generated, at.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) }
        });
        var data = new XlsxSheet(M.Data, built.Columns.Select(c => c.Label).ToList(), built.Rows.Select(r => (IReadOnlyList<object?>)r).ToList());
        var safe = new string(title.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_').ToArray());
        var name = string.Format(M.FileNameFormat, safe, at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        return ApiResponse<ReportFile>.Success(new ReportFile(XlsxWriter.Write(new[] { summary, data }), name, XlsxWriter.ContentType));
    }

    private async Task<(ReportBuilderEngine.Built? Built, ReportScope? Scope, ReportDefinitionDto? Definition, ApiResponse<bool>? Failure)> BuildAsync(
        ReportDefinitionDto request, bool allCompanies, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(allCompanies, cancellationToken);
        if (access.Scope is not { } scope) return (null, null, null, ApiResponse<bool>.Fail(access.Error!));

        var dataset = ReportBuilderCatalog.Find(request?.Dataset);
        if (request == null || dataset == null) return (null, scope, null, Invalid<bool>(new List<FieldError> { new("dataset", M.ChooseDataset) }));

        // MT-P-03: payslips are not shown in support mode without superadmin.tenant.sensitive.
        if (dataset.NeedsPayroll && scope.Actor.CanSeePayroll && !scope.ManagerId.HasValue && !_tenant.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted, ReportMessages.PayrollNotAvailableInSupport);
        }

        var definition = ReportBuilderEngine.Normalize(request with { Columns = request.Columns ?? Array.Empty<string>() }, dataset);
        var errors = ReportBuilderEngine.Problems(definition, Payroll(scope));
        if (errors.Count > 0) return (null, scope, definition, Invalid<bool>(errors));

        var limit = ReportBuilderLimits.MaxRows + 1;
        var ids = scope.CompanyIds;
        var from = definition.From ?? Today;
        var to = definition.To ?? Today;
        IReadOnlyList<object> rows = dataset.Key switch
        {
            ReportBuilderCatalog.Employees => (await _reports.GetEmployeeRowsAsync(ids, scope.ManagerId, limit, cancellationToken)).Cast<object>().ToList(),
            ReportBuilderCatalog.Leave => (await _reports.GetLeaveRowsAsync(ids, scope.ManagerId, from, to, limit, cancellationToken)).Cast<object>().ToList(),
            ReportBuilderCatalog.Attendance => (await _reports.GetAttendanceRowsAsync(ids, scope.ManagerId, from, to, limit, cancellationToken)).Cast<object>().ToList(),
            ReportBuilderCatalog.Overtime => (await _reports.GetOvertimeRowsAsync(ids, scope.ManagerId, from, to, limit, cancellationToken)).Cast<object>().ToList(),
            _ => (await _reports.GetPayslipRowsAsync(ids, from.Year * 12 + from.Month, to.Year * 12 + to.Month, limit, cancellationToken)).Cast<object>().ToList()
        };
        if (rows.Count > ReportBuilderLimits.MaxRows)
        {
            return (null, scope, definition, ApiResponse<bool>.Fail(string.Format(M.TooManyRowsFormat, ReportBuilderLimits.MaxRows.ToString("N0", CultureInfo.InvariantCulture))));
        }

        var ctx = new ReportRowContext(scope.CompanyName, Today, Ist);
        return (ReportBuilderEngine.Run(definition, dataset, rows, ctx), scope, definition, null);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SavedReportDto>> Handle(SaveReportCommand request, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(false, cancellationToken);
        if (access.Scope is not { } scope) return ApiResponse<SavedReportDto>.Fail(access.Error!);
        if (_tenant.ResolveCompanyId() is not { } companyId) return ApiResponse<SavedReportDto>.Fail(M.NoCompany);
        if (await UserIdAsync(cancellationToken) is not { } userId) return ApiResponse<SavedReportDto>.Fail(ReportMessages.ActionNotAllowed);

        var errors = new List<FieldError>();
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0) errors.Add(new("name", M.EnterName));
        else if (name.Length > SavedReport.NameMaxLength) errors.Add(new("name", string.Format(M.NameTooLongFormat, SavedReport.NameMaxLength)));

        var dataset = ReportBuilderCatalog.Find(request.Definition?.Dataset);
        ReportDefinitionDto? definition = null;
        if (request.Definition == null || dataset == null) errors.Add(new("dataset", M.ChooseDataset));
        else
        {
            definition = ReportBuilderEngine.Normalize(request.Definition with { Columns = request.Definition.Columns ?? Array.Empty<string>() }, dataset);
            errors.AddRange(ReportBuilderEngine.Problems(definition, Payroll(scope)));
        }

        SavedReport? report = null;
        if (request.Id is { } id)
        {
            report = await _saved.GetInCompanyAsync(companyId, id, cancellationToken);
            if (report == null || (report.OwnerUserId != userId && !report.IsShared)) return ApiResponse<SavedReportDto>.Fail(M.NotFound);
            if (report.OwnerUserId != userId) return ApiResponse<SavedReportDto>.Fail(M.NotYours);
        }

        if (name.Length > 0 && errors.All(e => e.Field != "name") && await _saved.NameTakenAsync(companyId, userId, name, report?.Id, cancellationToken))
        {
            errors.Add(new("name", string.Format(M.NameTakenFormat, name)));
        }

        if (errors.Count > 0) return Invalid<SavedReportDto>(errors);

        var json = JsonSerializer.Serialize(definition, Json);
        if (report == null)
        {
            report = SavedReport.Create(companyId, userId, name, dataset!.Key, json, request.IsShared);
            await _saved.AddAsync(report, cancellationToken);
        }
        else
        {
            report.Change(name, dataset!.Key, json, request.IsShared);
            _saved.Update(report);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        return ApiResponse<SavedReportDto>.Success(ToDto(report, $"{user?.FirstName} {user?.LastName}".Trim(), userId, definition!), M.Saved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteSavedReportCommand request, CancellationToken cancellationToken)
    {
        var access = await _scopes.ResolveAsync(false, cancellationToken);
        if (access.Scope == null) return ApiResponse<bool>.Fail(access.Error!);
        if (_tenant.ResolveCompanyId() is not { } companyId) return ApiResponse<bool>.Fail(M.NoCompany);
        if (await UserIdAsync(cancellationToken) is not { } userId) return ApiResponse<bool>.Fail(ReportMessages.ActionNotAllowed);

        var report = await _saved.GetInCompanyAsync(companyId, request.Id, cancellationToken);
        if (report == null || (report.OwnerUserId != userId && !report.IsShared)) return ApiResponse<bool>.Fail(M.NotFound);
        if (report.OwnerUserId != userId) return ApiResponse<bool>.Fail(M.NotYours);
        _saved.Remove(report);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, M.Deleted);
    }
}
