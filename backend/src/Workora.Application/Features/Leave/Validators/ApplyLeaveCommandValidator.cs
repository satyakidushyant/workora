using FluentValidation;
using Workora.Application.Features.Leave.Commands;
using Workora.Shared.Constants.Messages;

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
        RuleFor(x => x.LeaveTypeId).GreaterThan(0).WithMessage(LeaveMessages.ChooseLeaveType);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(LeaveMessages.ReasonIsRequired)
            .MaximumLength(500).WithMessage(LeaveMessages.ReasonMustBe500CharactersOr);
        RuleFor(x => x.EndDate).Must((cmd, end) => end >= cmd.StartDate).WithMessage(LeaveMessages.EndDateMustBeOnOr);
        RuleFor(x => x.EndDate).Must((cmd, end) => end.Year == cmd.StartDate.Year)
            .WithMessage(LeaveMessages.LeaveCannotCrossIntoNextYear);
        RuleFor(x => x.EndDate).Must((cmd, end) => !cmd.HalfDay || end == cmd.StartDate)
            .WithMessage(LeaveMessages.HalfDayMustStartAndEnd);
    }
}
