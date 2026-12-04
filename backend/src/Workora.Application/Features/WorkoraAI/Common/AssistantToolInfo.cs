using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.WorkoraAI.Common;

/// <summary>A lookup the assistant can make, and what it needs: the same module and permission as the matching API call (FR-36.4).</summary>
/// <param name="Topic">The topic it answers.</param>
/// <param name="Name">The tool name given to Claude.</param>
/// <param name="ModuleCode">The module the company's plan must include.</param>
/// <param name="Permission">The permission the caller needs; null when any signed-in user may call the API.</param>
/// <param name="Description">The tool description given to Claude.</param>
/// <param name="TakesSearch">True when the tool takes search words.</param>
public record AssistantToolInfo(AssistantTopic Topic, string Name, string ModuleCode, string? Permission, string Description, bool TakesSearch = false)
{
    /// <summary>Every lookup, one per topic.</summary>
    public static readonly IReadOnlyList<AssistantToolInfo> All =
    [
        new(AssistantTopic.LeaveBalance, "get_my_leave_balances", ModuleCodes.LeaveManagement, null, AiMessages.ToolLeaveBalance),
        new(AssistantTopic.AttendanceToday, "get_my_attendance_today", ModuleCodes.Attendance, PolicyNames.Attendance.Self, AiMessages.ToolAttendanceToday),
        new(AssistantTopic.AttendanceMonth, "get_my_attendance_this_month", ModuleCodes.Attendance, PolicyNames.Attendance.Self, AiMessages.ToolAttendanceMonth),
        new(AssistantTopic.Payslip, "get_my_latest_payslip", ModuleCodes.Payroll, PolicyNames.Payroll.Self, AiMessages.ToolPayslip),
        new(AssistantTopic.Policies, "find_company_policies", ModuleCodes.Policies, PolicyNames.Policies.View, AiMessages.ToolPolicies, TakesSearch: true),
        new(AssistantTopic.Documents, "get_my_documents", ModuleCodes.Documents, null, AiMessages.ToolDocuments),
        new(AssistantTopic.Tasks, "get_my_open_tasks", ModuleCodes.Tasks, PolicyNames.Tasks.View, AiMessages.ToolTasks),
        new(AssistantTopic.Holidays, "get_next_holidays", ModuleCodes.Holidays, PolicyNames.Holidays.View, AiMessages.ToolHolidays)
    ];

    /// <summary>The lookup of a topic.</summary>
    public static AssistantToolInfo Of(AssistantTopic topic) => All.First(t => t.Topic == topic);
}
