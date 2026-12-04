using System.Globalization;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Documents.DTOs;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Policies.DTOs;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.WorkoraAI.Common;

/// <summary>Turns what a lookup read into an answer text and figures. Pure: no data access.</summary>
public static class AssistantAnswers
{
    /// <summary>The offset of the times shown (IST).</summary>
    public static readonly TimeSpan ShownOffset = TimeSpan.FromHours(5.5);

    private static string F(string format, params object?[] args) => string.Format(CultureInfo.InvariantCulture, format, args);

    private static AssistantFactDto Fact(string label, string value) => new(label, value);

    /// <summary>Leave balances of a year.</summary>
    public static AssistantToolResult LeaveBalance(IReadOnlyList<LeaveBalanceDto> balances, int year)
    {
        if (balances.Count == 0) return new(AssistantTopic.LeaveBalance, true, F(AiMessages.NoLeaveBalancesFormat, year), []);
        var facts = balances.OrderBy(b => b.LeaveTypeName)
            .Select(b => Fact(b.LeaveTypeName, b.PendingDays > 0
                ? F(AiMessages.DaysLeftPendingFormat, b.AvailableDays, b.AllocatedDays, b.PendingDays)
                : F(AiMessages.DaysLeftFormat, b.AvailableDays, b.AllocatedDays)))
            .ToList();
        return new(AssistantTopic.LeaveBalance, true, F(AiMessages.LeaveBalanceFormat, year), facts);
    }

    /// <summary>Attendance of today.</summary>
    public static AssistantToolResult AttendanceToday(IReadOnlyList<AttendanceRecordDto> records, DateOnly today)
    {
        var record = records.FirstOrDefault(r => r.AttendanceDate == today);
        string reply;
        if (record?.CheckInTime is { } checkIn)
        {
            var shownIn = checkIn.ToOffset(ShownOffset);
            reply = record.CheckOutTime is { } checkOut
                ? F(AiMessages.CheckedInOutFormat, shownIn, checkOut.ToOffset(ShownOffset), record.WorkingHours)
                : F(AiMessages.CheckedInFormat, shownIn);
        }
        else
        {
            reply = record != null ? F(AiMessages.MarkedTodayFormat, StatusLabel(record.Status)) : AiMessages.NotCheckedIn;
        }
        return new(AssistantTopic.AttendanceToday, true, reply, []);
    }

    /// <summary>Attendance of the month so far.</summary>
    public static AssistantToolResult AttendanceMonth(AttendanceSummaryDto summary, DateOnly today)
    {
        var attended = summary.PresentDays + summary.LateDays + summary.HalfDays;
        var facts = new List<AssistantFactDto>
        {
            Fact(AiMessages.PresentDays, summary.PresentDays.ToString(CultureInfo.InvariantCulture)),
            Fact(AiMessages.LateDays, summary.LateDays.ToString(CultureInfo.InvariantCulture)),
            Fact(AiMessages.HalfDays, summary.HalfDays.ToString(CultureInfo.InvariantCulture)),
            Fact(AiMessages.AbsentDays, summary.AbsentDays.ToString(CultureInfo.InvariantCulture)),
            Fact(AiMessages.LeaveDays, summary.LeaveDays.ToString(CultureInfo.InvariantCulture)),
            Fact(AiMessages.HoursWorked, F(AiMessages.HoursFormat, summary.TotalHoursWorked))
        };
        return new(AssistantTopic.AttendanceMonth, true,
            F(AiMessages.AttendanceMonthFormat, today.ToDateTime(TimeOnly.MinValue), attended, summary.TotalWorkingDays), facts);
    }

    /// <summary>The latest payslip.</summary>
    public static AssistantToolResult Payslip(IReadOnlyList<PayslipDto> payslips)
    {
        var latest = payslips.OrderByDescending(p => p.PeriodYear).ThenByDescending(p => p.PeriodMonth).FirstOrDefault();
        if (latest == null) return new(AssistantTopic.Payslip, true, AiMessages.NoPayslips, []);
        var month = new DateTime(latest.PeriodYear, latest.PeriodMonth, 1);
        var facts = new List<AssistantFactDto>
        {
            Fact(AiMessages.GrossPay, F(AiMessages.AmountFormat, latest.GrossSalary)),
            Fact(AiMessages.Deductions, F(AiMessages.AmountFormat, latest.TotalDeductions)),
            Fact(AiMessages.NetPay, F(AiMessages.AmountFormat, latest.NetSalary)),
            Fact(AiMessages.Payment, latest.PaymentStatus == PaymentStatus.Paid && latest.PaymentDate is { } paid
                ? F(AiMessages.PaidOnFormat, paid.ToOffset(ShownOffset))
                : AiMessages.NotPaid)
        };
        return new(AssistantTopic.Payslip, true, F(AiMessages.PayslipFormat, month, latest.NetSalary), facts);
    }

    /// <summary>Published policies, all or matching a search.</summary>
    public static AssistantToolResult Policies(IReadOnlyList<PolicyListItemDto> policies, int total, string? search)
    {
        if (total == 0)
        {
            return new(AssistantTopic.Policies, true, search == null ? AiMessages.NoPolicies : F(AiMessages.NoPoliciesFoundFormat, search), []);
        }
        var reply = search == null ? F(AiMessages.PoliciesFormat, total) : F(AiMessages.PoliciesFoundFormat, total, search);
        var toAcknowledge = policies.Count(p => p.NeedsMyAcknowledgment);
        if (toAcknowledge > 0) reply += F(AiMessages.PoliciesToAcknowledgeFormat, toAcknowledge);
        var facts = policies
            .OrderByDescending(p => p.NeedsMyAcknowledgment)
            .ThenBy(p => p.Title)
            .Take(AssistantLimits.MaxPolicies)
            .Select(p => Fact(p.Title, p.NeedsMyAcknowledgment
                ? AiMessages.NeedsYourAcknowledgment
                : !string.IsNullOrWhiteSpace(p.Summary) ? p.Summary!
                : p.EffectiveDate is { } from ? F(AiMessages.EffectiveFromFormat, from.ToDateTime(TimeOnly.MinValue)) : string.Empty))
            .ToList();
        return new(AssistantTopic.Policies, true, reply, facts);
    }

    /// <summary>The caller's documents, those needing attention first.</summary>
    public static AssistantToolResult Documents(IReadOnlyList<DocumentDto> documents)
    {
        if (documents.Count == 0) return new(AssistantTopic.Documents, true, AiMessages.NoDocuments, []);
        var shown = documents.Select(d => (Document: d, Attention: NeedsAttention(d))).ToList();
        var attention = shown.Count(s => s.Attention);
        var reply = F(AiMessages.DocumentsFormat, documents.Count) + (attention > 0 ? F(AiMessages.DocumentsAttentionFormat, attention) : string.Empty);
        var facts = shown
            .OrderByDescending(s => s.Attention)
            .ThenBy(s => s.Document.Title)
            .Take(AssistantLimits.MaxDocuments)
            .Select(s => Fact(s.Document.Title, DocumentState(s.Document)))
            .ToList();
        return new(AssistantTopic.Documents, true, reply, facts);
    }

    /// <summary>Open tasks given to the caller, overdue first.</summary>
    public static AssistantToolResult Tasks(IReadOnlyList<TaskDto> tasks)
    {
        var open = tasks.Where(t => t.Status is not (TaskItemStatus.Completed or TaskItemStatus.Cancelled)).ToList();
        if (open.Count == 0) return new(AssistantTopic.Tasks, true, AiMessages.NoTasks, []);
        var overdue = open.Count(t => t.IsOverdue);
        var reply = F(AiMessages.TasksFormat, open.Count) + (overdue > 0 ? F(AiMessages.TasksOverdueFormat, overdue) : string.Empty);
        var facts = open
            .OrderByDescending(t => t.IsOverdue)
            .ThenBy(t => t.DueDate)
            .Take(AssistantLimits.MaxTasks)
            .Select(t => Fact(t.Title, F(t.IsOverdue ? AiMessages.OverdueFormat : AiMessages.DueFormat, t.DueDate.ToDateTime(TimeOnly.MinValue))))
            .ToList();
        return new(AssistantTopic.Tasks, true, reply, facts);
    }

    /// <summary>The next holidays from today.</summary>
    public static AssistantToolResult Holidays(IEnumerable<HolidayDto> holidays, DateOnly today)
    {
        var next = holidays.Where(h => h.IsActive && h.Date >= today)
            .GroupBy(h => (h.Date, h.Name)).Select(g => g.First())
            .OrderBy(h => h.Date)
            .Take(AssistantLimits.MaxHolidays)
            .Select(h => Fact(h.Name, F(AiMessages.HolidayDateFormat, h.Date.ToDateTime(TimeOnly.MinValue))))
            .ToList();
        return new(AssistantTopic.Holidays, true, next.Count == 0 ? AiMessages.NoHolidays : AiMessages.HolidaysFormat, next);
    }

    private static bool NeedsAttention(DocumentDto d) =>
        d.Status == DocumentStatus.Rejected || d.DaysToExpiry is { } days && days <= DocumentLimits.ExpiringWithinDays;

    private static string DocumentState(DocumentDto d) => d switch
    {
        { Status: DocumentStatus.Rejected } => AiMessages.DocumentRejected,
        { DaysToExpiry: < 0 } => AiMessages.DocumentExpired,
        { DaysToExpiry: { } days } when days <= DocumentLimits.ExpiringWithinDays => F(AiMessages.DocumentExpiresInFormat, days),
        { Status: DocumentStatus.Submitted } => AiMessages.DocumentPending,
        _ => AiMessages.DocumentVerified
    };

    private static string StatusLabel(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present => AiMessages.StatusPresent,
        AttendanceStatus.Late => AiMessages.StatusLate,
        AttendanceStatus.HalfDay => AiMessages.StatusHalfDay,
        AttendanceStatus.Absent => AiMessages.StatusAbsent,
        AttendanceStatus.OnLeave => AiMessages.StatusOnLeave,
        AttendanceStatus.Holiday => AiMessages.StatusHoliday,
        _ => AiMessages.StatusWeekend
    };
}
