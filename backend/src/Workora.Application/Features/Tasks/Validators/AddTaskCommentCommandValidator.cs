using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.Commands;

namespace Workora.Application.Features.Tasks.Validators;

/// <summary>Validates <see cref="AddTaskCommentCommand"/>.</summary>
public class AddTaskCommentCommandValidator : AbstractValidator<AddTaskCommentCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AddTaskCommentCommandValidator() => RuleFor(x => x.Body).NotEmpty().WithMessage("Write a comment.").MaximumLength(2000);
}
