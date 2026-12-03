using FluentValidation;
using MediatR;
using Workora.Application.Features.Attendance.Commands;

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
        RuleFor(x => x.Records).NotEmpty().WithMessage("At least one attendance record must be provided.");
    }
}
