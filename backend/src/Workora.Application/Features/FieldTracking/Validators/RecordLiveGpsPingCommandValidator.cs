using FluentValidation;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FieldTracking.Validators;

/// <summary>
/// Validator for <see cref="RecordLiveGpsPingCommand"/>.
/// </summary>
public class RecordLiveGpsPingCommandValidator : AbstractValidator<RecordLiveGpsPingCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="RecordLiveGpsPingCommand"/>.
    /// </summary>
    public RecordLiveGpsPingCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidEmployeeIdIsRequired);
    }
}
