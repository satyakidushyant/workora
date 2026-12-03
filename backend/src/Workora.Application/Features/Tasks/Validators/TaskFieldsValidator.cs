using FluentValidation;
using Workora.Application.Features.Tasks.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Tasks.Validators;

/// <summary>Shared rules for create and update.</summary>
public abstract class TaskFieldsValidator<T> : AbstractValidator<T> where T : TaskFields
{
    /// <summary>Initializes the rules.</summary>
    protected TaskFieldsValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage(TaskMessages.EnterTitle).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.DueDate).NotEmpty().WithMessage(TaskMessages.EnterDueDate);
    }
}
