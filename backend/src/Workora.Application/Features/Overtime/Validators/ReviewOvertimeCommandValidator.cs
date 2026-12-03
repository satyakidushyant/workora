using FluentValidation;
using MediatR;
using Workora.Application.Features.Overtime.Commands;

namespace Workora.Application.Features.Overtime.Validators;

/// <summary>Validates <see cref="ReviewOvertimeCommand"/>.</summary>
public class ReviewOvertimeCommandValidator : AbstractValidator<ReviewOvertimeCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReviewOvertimeCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Comments).NotEmpty().When(x => !x.Approve).WithMessage("Give a reason.");
        RuleFor(x => x.Comments).MaximumLength(500);
    }
}
