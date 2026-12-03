using FluentValidation;
using MediatR;
using Workora.Application.Features.Overtime.Commands;
using Workora.Application.Features.Overtime.Common;

namespace Workora.Application.Features.Overtime.Validators;

/// <summary>Validates <see cref="CreateOvertimeCommand"/>.</summary>
public class CreateOvertimeCommandValidator : AbstractValidator<CreateOvertimeCommand>
{
    /// <summary>Initializes the rules.</summary>
    public CreateOvertimeCommandValidator()
    {
        RuleFor(x => x.OvertimeDate).NotEmpty().WithMessage("Enter the date.");
        RuleFor(x => x).Must(x => Domain.Entities.OvertimeRequest.HoursBetween(x.StartTime, x.EndTime) is >= OvertimeLimits.MinHours and <= OvertimeLimits.MaxHours)
            .WithName("EndTime").WithMessage("Overtime must be between 30 minutes and 12 hours.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Say what the overtime is for.").MaximumLength(500);
    }
}
