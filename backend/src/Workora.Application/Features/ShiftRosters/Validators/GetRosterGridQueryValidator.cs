using FluentValidation;
using Workora.Application.Features.ShiftRosters.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.ShiftRosters.Validators;

/// <summary>Validates <see cref="GetRosterGridQuery"/>.</summary>
public class GetRosterGridQueryValidator : AbstractValidator<GetRosterGridQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetRosterGridQueryValidator"/> class.</summary>
    public GetRosterGridQueryValidator()
    {
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage(ShiftRosterMessages.ChooseValidMonth);
        RuleFor(x => x.Year).InclusiveBetween(RosterLimits.MinGridYear, RosterLimits.MaxGridYear).WithMessage(ShiftRosterMessages.ChooseValidMonth);
    }
}
