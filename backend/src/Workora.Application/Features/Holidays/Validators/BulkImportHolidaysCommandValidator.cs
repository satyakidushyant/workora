using FluentValidation;
using Workora.Application.Features.Holidays.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Holidays.Validators;

/// <summary>
/// Validator for <see cref="BulkImportHolidaysCommand"/>.
/// </summary>
public class BulkImportHolidaysCommandValidator : AbstractValidator<BulkImportHolidaysCommand>
{
    /// <summary>
    /// Initializes validation rules for BulkImportHolidaysCommand.
    /// </summary>
    public BulkImportHolidaysCommandValidator()
    {
        RuleFor(x => x.Holidays)
            .NotEmpty().WithMessage(HolidayMessages.HolidayImportListCannotBeEmpty);
    }
}
