using System.Globalization;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Commands;
using Workora.Application.Features.Notifications.Common;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Handlers;

/// <summary>Handles <see cref="RunRemindersCommand"/> for the active company.</summary>
public sealed class RunRemindersCommandHandler : IRequestHandler<RunRemindersCommand, ApiResponse<ReminderRunDto>>
{
    private readonly IReminderSender _sender;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="RunRemindersCommandHandler"/> class.</summary>
    public RunRemindersCommandHandler(IReminderSender sender, ITenantContext tenant, IDateTimeProvider clock)
    {
        _sender = sender;
        _tenant = tenant;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ReminderRunDto>> Handle(RunRemindersCommand request, CancellationToken cancellationToken)
    {
        if (_tenant.CompanyId is not { } companyId) return ApiResponse<ReminderRunDto>.Fail(NotificationMessages.NoActiveCompany);
        var run = await _sender.SendDueAsync(companyId, _clock.UtcNow, cancellationToken);
        return ApiResponse<ReminderRunDto>.Success(run,
            string.Format(CultureInfo.InvariantCulture, NotificationMessages.RemindersSentFormat, run.MissedPunches, run.Documents, run.Summaries));
    }
}
