using FluentValidation;
using Workora.Application.Features.Notifications.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Notifications.Validators;

/// <summary>Checks <see cref="MarkNotificationReadCommand"/>.</summary>
public class MarkNotificationReadCommandValidator : AbstractValidator<MarkNotificationReadCommand>
{
    /// <summary>Initializes the rules.</summary>
    public MarkNotificationReadCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(NotificationMessages.ValidIdIsRequired);
    }
}
