using FluentValidation;
using Workora.Application.Features.Notifications.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Notifications.Validators;

/// <summary>
/// Validator for <see cref="MarkNotificationReadCommand"/>.
/// </summary>
public class MarkNotificationReadCommandValidator : AbstractValidator<MarkNotificationReadCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="MarkNotificationReadCommand"/>.
    /// </summary>
    public MarkNotificationReadCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(NotificationMessages.ValidIdIsRequired);
    }
}
