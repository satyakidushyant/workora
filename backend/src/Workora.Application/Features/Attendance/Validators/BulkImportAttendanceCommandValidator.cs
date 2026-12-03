using FluentValidation;
using Workora.Application.Features.Attendance.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>
/// Validator for <see cref="BulkImportAttendanceCommand"/>.
/// </summary>
public class BulkImportAttendanceCommandValidator : AbstractValidator<BulkImportAttendanceCommand>
{
    /// <summary>
    /// Initializes validation rules for bulk attendance import.
    /// </summary>
    public BulkImportAttendanceCommandValidator()
    {
        RuleFor(x => x.Records).NotEmpty().WithMessage(AttendanceMessages.AtLeastOneAttendanceRecordMust);
    }
}
