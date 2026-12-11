using FluentValidation;
using Workora.Application.Features.ShiftRosters.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.ShiftRosters.Validators;

/// <summary>Validates <see cref="EndEmployeeRosterCommand"/>.</summary>
public class EndEmployeeRosterCommandValidator : AbstractValidator<EndEmployeeRosterCommand>
{
    /// <summary>Initializes a new instance of the <see cref="EndEmployeeRosterCommandValidator"/> class.</summary>
    public EndEmployeeRosterCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(ShiftRosterMessages.AssignmentNotFound);
        RuleFor(x => x.EndDate).NotEqual(default(DateOnly)).WithMessage(ShiftRosterMessages.EndDateRequired);
    }
}
