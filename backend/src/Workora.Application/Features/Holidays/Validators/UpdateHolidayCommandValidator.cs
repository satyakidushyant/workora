using FluentValidation;
using Workora.Application.Features.Holidays.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Holidays.Validators;

/// <summary>
/// Validator for <see cref="UpdateHolidayCommand"/>.
/// </summary>
public class UpdateHolidayCommandValidator : AbstractValidator<UpdateHolidayCommand>
{
    /// <summary>
    /// Initializes validation rules for updating a holiday.
    /// </summary>
    public UpdateHolidayCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(HolidayMessages.ValidHolidayIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150).WithMessage(HolidayMessages.HolidayNameIsRequired);
    }
}
