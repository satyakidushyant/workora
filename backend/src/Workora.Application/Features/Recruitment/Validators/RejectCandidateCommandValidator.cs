using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="RejectCandidateCommand"/>.
/// </summary>
public class RejectCandidateCommandValidator : AbstractValidator<RejectCandidateCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="RejectCandidateCommand"/>.
    /// </summary>
    public RejectCandidateCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Valid Id is required.");
    }
}
