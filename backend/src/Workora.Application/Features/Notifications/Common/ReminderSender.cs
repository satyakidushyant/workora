using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Notifications.Common;

/// <summary>What one run sent.</summary>
public sealed record ReminderRunDto(int MissedPunches, int Documents, int Summaries);

/// <summary>Sends a company's due reminders (missed punches and expiring documents), each once.</summary>
public interface IReminderSender
{
    /// <summary>Sends the company's reminders due at <paramref name="now"/> that were not sent before, and records them.</summary>
    Task<ReminderRunDto> SendDueAsync(int companyId, DateTimeOffset now, CancellationToken cancellationToken = default);
}

/// <summary>
/// Missed punches look at yesterday: each employee employed that day whose day <see cref="ReminderRules.Missed"/> flags is told once.
/// Documents look at expiry dates from 30 days ago to 30 days ahead: the employee is told when a document reaches a new stage (30 days,
/// 7 days, expired), and HR (<c>documents.manage</c>) gets one summary on a day any document of the company reached one. The notifications
/// and the <see cref="SentReminder"/> rows are saved together. Each part runs only while its company setting is on.
/// </summary>
public sealed class ReminderSender : IReminderSender
{
    private readonly IReminderRepository _reminders;
    private readonly ILossOfPayReader _daysOff;
    private readonly ICompanySettings _settings;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the <see cref="ReminderSender"/> class.</summary>
    public ReminderSender(IReminderRepository reminders, ILossOfPayReader daysOff, ICompanySettings settings, INotifier notifier, IUnitOfWork unitOfWork)
    {
        _reminders = reminders;
        _daysOff = daysOff;
        _settings = settings;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ReminderRunDto> SendDueAsync(int companyId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var today = ReminderRules.Today(now);
        var missed = await _settings.GetAsync(companyId, CompanySettingCatalog.MissedPunchReminders, cancellationToken) == 1m
            ? await MissedPunchesAsync(companyId, today.AddDays(-1), now, cancellationToken)
            : 0;
        var (documents, summaries) = await _settings.GetAsync(companyId, CompanySettingCatalog.DocumentExpiryReminders, cancellationToken) == 1m
            ? await DocumentsAsync(companyId, today, now, cancellationToken)
            : (0, 0);
        if (missed + documents + summaries > 0) await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new ReminderRunDto(missed, documents, summaries);
    }

    private async Task<int> MissedPunchesAsync(int companyId, DateOnly day, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var key = ReminderRules.DayKey(day);
        var sent = await _reminders.GetSentAsync(companyId, ReminderKind.MissedPunch, [key], cancellationToken);
        var employees = (await _reminders.GetEmployedOnAsync(companyId, day, cancellationToken)).Where(e => !sent.Contains((e.Id, key))).ToList();
        if (employees.Count == 0) return 0;

        var records = (await _reminders.GetAttendanceOnAsync(companyId, day, cancellationToken))
            .GroupBy(r => r.EmployeeId).ToDictionary(g => g.Key, g => g.First());
        var anyRecorded = records.Count > 0;
        if (!anyRecorded) return 0;
        var onLeave = await _reminders.GetOnLeaveAsync(companyId, day, cancellationToken);
        var corrections = await _reminders.GetOpenCorrectionsAsync(companyId, day, cancellationToken);
        var off = await _daysOff.DaysOffAsync(companyId, employees.Where(e => !records.ContainsKey(e.Id)).Select(e => (e, day)), cancellationToken);

        var count = 0;
        foreach (var e in employees)
        {
            var why = ReminderRules.Missed(records.GetValueOrDefault(e.Id), onLeave.Contains(e.Id), off.Contains((e.Id, day)), corrections.Contains(e.Id), anyRecorded);
            if (why == null) continue;
            await _notifier.NotifyAsync(NotificationRecipients.Employees(e.Id) with { IncludeActor = true },
                why == MissedPunch.NoCheckOut ? NotificationTexts.MissedCheckOut(day) : NotificationTexts.NoAttendance(day), cancellationToken);
            await _reminders.AddAsync(SentReminder.Create(companyId, ReminderKind.MissedPunch, e.Id, key, now), cancellationToken);
            count++;
        }
        return count;
    }

    private async Task<(int Documents, int Summaries)> DocumentsAsync(int companyId, DateOnly today, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var documents = await _reminders.GetExpiringDocumentsAsync(companyId, today.AddDays(-ReminderLimits.ExpiredWithinDays),
            today.AddDays(ReminderLimits.MonthDays), today, cancellationToken);
        var due = documents
            .Select(d => (Document: d, Stage: ReminderRules.Stage(d.ExpiryDate!.Value, today)))
            .Where(x => x.Stage != null)
            .Select(x => (x.Document, Stage: x.Stage!.Value))
            .ToList();
        if (due.Count == 0) return (0, 0);

        var keys = due.SelectMany(x => ReminderRules.CoveringKeys(x.Stage, x.Document.ExpiryDate!.Value)).Distinct().ToList();
        var sent = await _reminders.GetSentAsync(companyId, ReminderKind.DocumentExpiry, keys, cancellationToken);
        var count = 0;
        foreach (var (document, stage) in due)
        {
            var expiry = document.ExpiryDate!.Value;
            if (ReminderRules.CoveringKeys(stage, expiry).Any(k => sent.Contains((document.Id, k)))) continue;
            if (document.EmployeeId is { } employeeId)
            {
                await _notifier.NotifyAsync(NotificationRecipients.Employees(employeeId) with { IncludeActor = true },
                    NotificationTexts.DocumentExpiry(document.Title, expiry, stage == ExpiryStage.Expired, expiry == today), cancellationToken);
            }
            await _reminders.AddAsync(SentReminder.Create(companyId, ReminderKind.DocumentExpiry, document.Id, ReminderRules.StageKey(stage, expiry), now),
                cancellationToken);
            count++;
        }
        if (count == 0) return (0, 0);

        var todayKey = ReminderRules.DayKey(today);
        if ((await _reminders.GetSentAsync(companyId, ReminderKind.DocumentExpirySummary, [todayKey], cancellationToken)).Count > 0) return (count, 0);
        var expired = due.Count(x => x.Stage == ExpiryStage.Expired);
        await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Documents.Manage, companyId) with { IncludeActor = true },
            NotificationTexts.DocumentsSummary(due.Count - expired, expired), cancellationToken);
        await _reminders.AddAsync(SentReminder.Create(companyId, ReminderKind.DocumentExpirySummary, 0, todayKey, now), cancellationToken);
        return (count, 1);
    }
}
