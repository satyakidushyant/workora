using FluentValidation;
using Workora.Application.Features.Overtime.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Overtime.Validators;

/// <summary>Validates <see cref="CreateOvertimeCommand"/>.</summary>
public class CreateOvertimeCommandValidator : AbstractValidator<CreateOvertimeCommand>
{
    /// <summary>Initializes the rules.</summary>
    public CreateOvertimeCommandValidator()
    {
        RuleFor(x => x.OvertimeDate).NotEmpty().WithMessage(OvertimeMessages.EnterDate);
        RuleFor(x => x).Must(x => Domain.Entities.OvertimeRequest.HoursBetween(x.StartTime, x.EndTime) is >= OvertimeLimits.MinHours and <= OvertimeLimits.MaxHours)
            .WithName("EndTime").WithMessage(OvertimeMessages.OvertimeMustBeBetween30Minutes);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(OvertimeMessages.SayWhatOvertimeIsFor).MaximumLength(500);
    }
}
