using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.Commands;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="AssignAssetCommand"/>.</summary>
public class AssignAssetCommandValidator : AbstractValidator<AssignAssetCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AssignAssetCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Choose an employee.");
        RuleFor(x => x.AssignedDate).NotEmpty().WithMessage("Enter the date.");
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
