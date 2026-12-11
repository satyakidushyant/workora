using FluentValidation;
using Workora.Application.Features.ShiftRosters.Common;
using Workora.Application.Features.ShiftRosters.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.ShiftRosters.Validators;

/// <summary>Validates <see cref="CreateShiftRosterCommand"/>.</summary>
public class CreateShiftRosterCommandValidator : AbstractValidator<CreateShiftRosterCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CreateShiftRosterCommandValidator"/> class.</summary>
    public CreateShiftRosterCommandValidator()
    {
        ShiftRosterRules.AddFieldRules(this, x => x.Name, x => x.Description, x => x.Days);
    }
}
