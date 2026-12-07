using FluentValidation;
using Workora.Application.Features.Leave.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Leave.Validators;

/// <summary>
/// Validator for <see cref="UpdateLeaveTypeCommand"/>.
/// </summary>
public class UpdateLeaveTypeCommandValidator : AbstractValidator<UpdateLeaveTypeCommand>
{
    /// <summary>
    /// Initializes validation rules for updating a leave type.
    /// </summary>
    public UpdateLeaveTypeCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(LeaveMessages.ValidLeaveTypeIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage(LeaveMessages.LeaveTypeNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(LeaveMessages.LeaveTypeCodeIsRequired);
        RuleFor(x => x.AnnualQuota).GreaterThanOrEqualTo(0).WithMessage(LeaveMessages.AnnualQuotaCannotBeNegative)
            .LessThanOrEqualTo(366).WithMessage(LeaveMessages.AnnualQuotaCannotBeMoreThan);
        RuleFor(x => x.AccrualMethod).IsInEnum().WithMessage(LeaveMessages.ChooseHowLeaveIsCredited);
        RuleFor(x => x.CarryForwardLimit).GreaterThanOrEqualTo(0).WithMessage(LeaveMessages.CarryForwardCannotBeNegative)
            .LessThanOrEqualTo(366).WithMessage(LeaveMessages.CarryForwardCannotBeMoreThan);
        RuleFor(x => x.EncashMaxDaysPerYear).GreaterThan(0).When(x => x.IsEncashable == true).WithMessage(LeaveEncashmentMessages.EnterMaxDays);
        RuleFor(x => x.EncashMaxDaysPerYear).LessThanOrEqualTo(LeaveEncashmentLimits.MaxDaysPerYear).WithMessage(LeaveEncashmentMessages.MaxDaysTooHigh);
        RuleFor(x => x.EncashMinBalance).GreaterThanOrEqualTo(0).WithMessage(LeaveEncashmentMessages.MinBalanceCannotBeNegative);
    }
}
