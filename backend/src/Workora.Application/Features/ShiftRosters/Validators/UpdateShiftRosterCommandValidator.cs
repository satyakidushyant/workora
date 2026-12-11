using FluentValidation;
using Workora.Application.Features.ShiftRosters.Common;
using Workora.Application.Features.ShiftRosters.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.ShiftRosters.Validators;

/// <summary>Validates <see cref="UpdateShiftRosterCommand"/>.</summary>
public class UpdateShiftRosterCommandValidator : AbstractValidator<UpdateShiftRosterCommand>
{
    /// <summary>Initializes a new instance of the <see cref="UpdateShiftRosterCommandValidator"/> class.</summary>
    public UpdateShiftRosterCommandValidator()
    {
        RuleFor(x => x.Uuid).NotEmpty().WithMessage(ShiftRosterMessages.NotFound);
        ShiftRosterRules.AddFieldRules(this, x => x.Name, x => x.Description, x => x.Days);
    }
}
