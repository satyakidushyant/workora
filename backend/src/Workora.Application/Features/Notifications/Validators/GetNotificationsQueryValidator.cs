using FluentValidation;
using Workora.Application.Features.Notifications.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Notifications.Validators;

/// <summary>Checks the paging of <see cref="GetNotificationsQuery"/>.</summary>
public class GetNotificationsQueryValidator : AbstractValidator<GetNotificationsQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetNotificationsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, NotificationLimits.MaxPageSize).WithMessage(NotificationMessages.PageSizeTooLarge);
    }
}
