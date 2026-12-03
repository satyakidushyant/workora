using FluentValidation;
using Workora.Application.Features.Tasks.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Tasks.Validators;

/// <summary>Validates <see cref="AddTaskCommentCommand"/>.</summary>
public class AddTaskCommentCommandValidator : AbstractValidator<AddTaskCommentCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AddTaskCommentCommandValidator() => RuleFor(x => x.Body).NotEmpty().WithMessage(TaskMessages.WriteComment).MaximumLength(2000);
}
