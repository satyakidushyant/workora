using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Queries;
using Workora.Application.Features.Documents.Queries;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Holidays.Queries;
using Workora.Application.Features.Leave.Queries;
using Workora.Application.Features.Payroll.Queries;
using Workora.Application.Features.Policies.DTOs;
using Workora.Application.Features.Policies.Queries;
using Workora.Application.Features.Tasks.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.WorkoraAI.Common;

/// <summary>
/// Runs the assistant's lookups by sending the same queries the API sends, after the same module and permission checks the API's
/// filters make. The handlers then apply their own tenant, company and employee checks, so the assistant can never read more than
/// the caller could through the API (FR-36.4), and only the caller's tenant data is ever returned (FR-36.6).
/// </summary>
public class AssistantTools : IAssistantTools
{
    private readonly ISender _sender;
    private readonly ICurrentUserService _user;
    private readonly ITenantContext _tenant;
    private readonly ITenantSnapshotProvider _tenants;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="AssistantTools"/> class.</summary>
    public AssistantTools(ISender sender, ICurrentUserService user, ITenantContext tenant, ITenantSnapshotProvider tenants, IDateTimeProvider clock)
    {
        _sender = sender;
        _user = user;
        _tenant = tenant;
        _tenants = tenants;
        _clock = clock;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(AssistantAnswers.ShownOffset).DateTime);

    /// <summary>The modules of the caller's tenant; null when there is no tenant (platform scope), where modules are not checked.</summary>
    private async Task<TenantInfo?> TenantAsync(CancellationToken cancellationToken) =>
        _tenant.HasTenant && _tenant.TenantUuid is { } uuid ? await _tenants.GetByUuidAsync(uuid, cancellationToken) : null;

    private static bool InPlan(AssistantToolInfo tool, TenantInfo? tenant, bool hasTenant) => !hasTenant || tenant?.HasModule(tool.ModuleCode) == true;

    private bool Permitted(AssistantToolInfo tool) => tool.Permission == null || _user.HasPermission(tool.Permission);

    /// <inheritdoc />
    public async Task<IReadOnlyList<AssistantToolInfo>> AvailableAsync(CancellationToken cancellationToken)
    {
        var tenant = await TenantAsync(cancellationToken);
        return AssistantToolInfo.All.Where(t => InPlan(t, tenant, _tenant.HasTenant) && Permitted(t)).ToList();
    }

    /// <inheritdoc />
    public async Task<AssistantToolResult> RunAsync(AssistantTopic topic, string? search, CancellationToken cancellationToken)
    {
        var tool = AssistantToolInfo.Of(topic);
        if (!InPlan(tool, await TenantAsync(cancellationToken), _tenant.HasTenant)) return AssistantToolResult.Refused(topic, AiMessages.TopicNotInPlan);
        if (!Permitted(tool)) return AssistantToolResult.Refused(topic, AiMessages.TopicNotAllowed);

        try
        {
            return await LookUpAsync(topic, search, cancellationToken);
        }
        catch (TenantAccessException e)
        {
            return AssistantToolResult.Refused(topic, e.Message);
        }
    }

    private async Task<AssistantToolResult> LookUpAsync(AssistantTopic topic, string? search, CancellationToken cancellationToken)
    {
        var today = Today;
        switch (topic)
        {
            case AssistantTopic.LeaveBalance:
                return Read(topic, await _sender.Send(new GetMyLeaveBalancesQuery(today.Year), cancellationToken), d => AssistantAnswers.LeaveBalance(d, today.Year));
            case AssistantTopic.AttendanceToday:
                return Read(topic, await _sender.Send(new GetMyAttendanceQuery(today, today), cancellationToken), d => AssistantAnswers.AttendanceToday(d, today));
            case AssistantTopic.AttendanceMonth:
                return Read(topic, await _sender.Send(new GetMyAttendanceSummaryQuery(today.Year, today.Month), cancellationToken), d => AssistantAnswers.AttendanceMonth(d, today));
            case AssistantTopic.Payslip:
                return Read(topic, await _sender.Send(new GetMyPayslipsQuery(), cancellationToken), AssistantAnswers.Payslip);
            case AssistantTopic.Policies:
                return await PoliciesAsync(search, cancellationToken);
            case AssistantTopic.Documents:
                return Read(topic, await _sender.Send(new GetMyDocumentsQuery(), cancellationToken), d => AssistantAnswers.Documents(d.Documents));
            case AssistantTopic.Tasks:
                return Read(topic, await _sender.Send(new GetMyTasksQuery(MyTasksView.Assigned), cancellationToken), AssistantAnswers.Tasks);
            default:
                var holidays = new List<HolidayDto>();
                foreach (var year in new[] { today.Year, today.Year + 1 })
                {
                    var response = await _sender.Send(new GetHolidaysQuery(year), cancellationToken);
                    if (!response.IsSuccess) return Read(topic, response, _ => null!);
                    holidays.AddRange(response.Data?.Holidays ?? []);
                }
                return AssistantAnswers.Holidays(holidays, today);
        }
    }

    /// <summary>Published policies only (as everyone but HR sees them), matching the search; each word is tried when the whole search finds nothing.</summary>
    private async Task<AssistantToolResult> PoliciesAsync(string? search, CancellationToken cancellationToken)
    {
        var searches = search == null ? new List<string?> { null } : new List<string?> { search };
        if (search != null) searches.AddRange(search.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w != search));

        var found = new Dictionary<int, PolicyListItemDto>();
        var total = 0;
        foreach (var term in searches)
        {
            var response = await _sender.Send(new GetPoliciesQuery { Status = PolicyStatus.Published, SearchTerm = term, PageSize = AssistantLimits.PolicyPageSize }, cancellationToken);
            if (!response.IsSuccess) return Read(AssistantTopic.Policies, response, _ => null!);
            foreach (var item in response.Data!.Items) found.TryAdd(item.Id, item);
            total = term == search ? response.Data.TotalCount : found.Count;
            if (found.Count > 0) break;
        }
        return AssistantAnswers.Policies(found.Values.ToList(), Math.Max(total, found.Count), search);
    }

    private static AssistantToolResult Read<T>(AssistantTopic topic, ApiResponse<T> response, Func<T, AssistantToolResult> answer) =>
        response.IsSuccess && response.Data != null
            ? answer(response.Data)
            : AssistantToolResult.Refused(topic, response.Message ?? AiMessages.TopicNotAllowed);
}
