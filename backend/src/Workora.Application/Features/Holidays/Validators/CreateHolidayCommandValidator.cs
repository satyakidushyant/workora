using FluentValidation;
using Workora.Application.Features.Holidays.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Holidays.Validators;

/// <summary>
/// Validator for <see cref="CreateHolidayCommand"/>.
/// </summary>
public class CreateHolidayCommandValidator : AbstractValidator<CreateHolidayCommand>
{
    /// <summary>
    /// Initializes validation rules for creating a holiday.
    /// </summary>
    public CreateHolidayCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(HolidayMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150).WithMessage(HolidayMessages.HolidayNameIsRequired);
    }
}
