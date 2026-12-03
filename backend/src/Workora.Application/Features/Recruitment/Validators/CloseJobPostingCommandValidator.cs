using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>
/// Validator for <see cref="CloseJobPostingCommand"/>.
/// </summary>
public class CloseJobPostingCommandValidator : AbstractValidator<CloseJobPostingCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CloseJobPostingCommand"/>.
    /// </summary>
    public CloseJobPostingCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(RecruitmentMessages.ValidIdIsRequired);
    }
}
