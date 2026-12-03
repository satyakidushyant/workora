using FluentValidation;
using Workora.Application.Features.Notifications.Commands;

namespace Workora.Application.Features.Notifications.Validators;

/// <summary>
/// Validator for <see cref="MarkAllNotificationsReadCommand"/>.
/// </summary>
public class MarkAllNotificationsReadCommandValidator : AbstractValidator<MarkAllNotificationsReadCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="MarkAllNotificationsReadCommand"/>.
    /// </summary>
    public MarkAllNotificationsReadCommandValidator()
    {
    }
}
