using FluentValidation;
using Workora.Application.Features.Performance.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="AddParticipantsCommand"/>.</summary>
public class AddParticipantsCommandValidator : AbstractValidator<AddParticipantsCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AddParticipantsCommandValidator()
    {
        RuleFor(x => x.EmployeeIds).NotEmpty().When(x => !x.Everyone).WithMessage(PerformanceMessages.ChooseAtLeastOneEmployee);
        RuleFor(x => x.EmployeeIds.Count).LessThanOrEqualTo(1000);
    }
}
