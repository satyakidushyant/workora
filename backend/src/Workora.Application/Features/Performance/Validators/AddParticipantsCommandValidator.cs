using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="AddParticipantsCommand"/>.</summary>
public class AddParticipantsCommandValidator : AbstractValidator<AddParticipantsCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AddParticipantsCommandValidator()
    {
        RuleFor(x => x.EmployeeIds).NotEmpty().When(x => !x.Everyone).WithMessage("Choose at least one employee.");
        RuleFor(x => x.EmployeeIds.Count).LessThanOrEqualTo(1000);
    }
}
