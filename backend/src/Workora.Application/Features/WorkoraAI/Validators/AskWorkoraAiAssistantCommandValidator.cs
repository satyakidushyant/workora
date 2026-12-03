using FluentValidation;
using Workora.Application.Features.WorkoraAI.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.WorkoraAI.Validators;

/// <summary>
/// Validator for <see cref="AskWorkoraAiAssistantCommand"/>.
/// </summary>
public class AskWorkoraAiAssistantCommandValidator : AbstractValidator<AskWorkoraAiAssistantCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public AskWorkoraAiAssistantCommandValidator()
    {
        RuleFor(x => x.Prompt).NotEmpty().MaximumLength(1000).WithMessage(AiMessages.PromptCannotBeEmpty);
    }
}
