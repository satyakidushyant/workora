using FluentValidation;
using Workora.Application.Features.Leave.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Leave.Validators;

/// <summary>
/// Validator for <see cref="CreateLeaveTypeCommand"/>.
/// </summary>
public class CreateLeaveTypeCommandValidator : AbstractValidator<CreateLeaveTypeCommand>
{
    /// <summary>
    /// Initializes validation rules for creating a leave type.
    /// </summary>
    public CreateLeaveTypeCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(LeaveMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage(LeaveMessages.LeaveTypeNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(LeaveMessages.LeaveTypeCodeIsRequired);
        RuleFor(x => x.AnnualQuota).GreaterThanOrEqualTo(0).WithMessage(LeaveMessages.AnnualQuotaCannotBeNegative)
            .LessThanOrEqualTo(366).WithMessage(LeaveMessages.AnnualQuotaCannotBeMoreThan);
        RuleFor(x => x.AccrualMethod).IsInEnum().WithMessage(LeaveMessages.ChooseHowLeaveIsCredited);
        RuleFor(x => x.CarryForwardLimit).GreaterThanOrEqualTo(0).WithMessage(LeaveMessages.CarryForwardCannotBeNegative)
            .LessThanOrEqualTo(366).WithMessage(LeaveMessages.CarryForwardCannotBeMoreThan);
        RuleFor(x => x.EncashMaxDaysPerYear).GreaterThan(0).When(x => x.IsEncashable).WithMessage(LeaveEncashmentMessages.EnterMaxDays);
        RuleFor(x => x.EncashMaxDaysPerYear).LessThanOrEqualTo(LeaveEncashmentLimits.MaxDaysPerYear).WithMessage(LeaveEncashmentMessages.MaxDaysTooHigh);
        RuleFor(x => x.EncashMinBalance).GreaterThanOrEqualTo(0).WithMessage(LeaveEncashmentMessages.MinBalanceCannotBeNegative);
    }
}
