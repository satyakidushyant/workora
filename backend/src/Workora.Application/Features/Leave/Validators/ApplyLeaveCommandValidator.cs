using FluentValidation;
using Workora.Application.Features.Leave.Commands;

namespace Workora.Application.Features.Leave.Validators;

/// <summary>
/// Validator for <see cref="ApplyLeaveCommand"/>.
/// </summary>
public class ApplyLeaveCommandValidator : AbstractValidator<ApplyLeaveCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ApplyLeaveCommandValidator"/> class.
    /// </summary>
    public ApplyLeaveCommandValidator()
    {
        RuleFor(x => x.LeaveTypeId).GreaterThan(0).WithMessage("Choose a leave type.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Reason is required.")
            .MaximumLength(500).WithMessage("Reason must be 500 characters or fewer.");
        RuleFor(x => x.EndDate).Must((cmd, end) => end >= cmd.StartDate).WithMessage("End date must be on or after start date.");
        RuleFor(x => x.EndDate).Must((cmd, end) => end.Year == cmd.StartDate.Year)
            .WithMessage("Leave cannot cross into the next year. Apply separately for each year.");
        RuleFor(x => x.EndDate).Must((cmd, end) => !cmd.HalfDay || end == cmd.StartDate)
            .WithMessage("A half day must start and end on the same day.");
    }
}
