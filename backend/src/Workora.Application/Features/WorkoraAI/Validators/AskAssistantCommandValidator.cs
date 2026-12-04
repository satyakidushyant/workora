using FluentValidation;
using Workora.Application.Features.WorkoraAI.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.WorkoraAI.Validators;

/// <summary>Validator for <see cref="AskAssistantCommand"/>.</summary>
public class AskAssistantCommandValidator : AbstractValidator<AskAssistantCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public AskAssistantCommandValidator()
    {
        RuleFor(x => x.Question).Must(q => !string.IsNullOrWhiteSpace(q)).WithMessage(AiMessages.QuestionRequired)
            .MaximumLength(AssistantLimits.MaxQuestionLength).WithMessage(AiMessages.QuestionTooLong);
        RuleFor(x => x.History).Must(h => h == null || h.Count <= AssistantLimits.MaxHistoryTurns).WithMessage(AiMessages.HistoryTooLong);
        RuleForEach(x => x.History).Must(t => t != null && !string.IsNullOrWhiteSpace(t.Text) && t.Text.Length <= AssistantLimits.MaxHistoryTextLength)
            .WithMessage(AiMessages.HistoryTurnInvalid);
    }
}
