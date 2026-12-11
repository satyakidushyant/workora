using FluentValidation;
using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Holidays.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Holidays.Validators;

/// <summary>Rules every holiday meets.</summary>
public abstract class HolidayFieldsValidator<T> : AbstractValidator<T> where T : IHolidayFields
{
    /// <summary>Initializes the rules.</summary>
    protected HolidayFieldsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage(HolidayMessages.NameRequired)
            .MaximumLength(HolidayLimits.NameMaxLength).WithMessage(HolidayMessages.NameTooLong);
        RuleFor(x => x.Date).Must(d => d.Year >= HolidayLimits.MinYear && d.Year <= HolidayLimits.MaxYear).WithMessage(HolidayMessages.DateOutOfRange);
        RuleFor(x => x.Type).IsInEnum().WithMessage(HolidayMessages.TypeInvalid);
        RuleFor(x => x.BranchId).NotEqual(Guid.Empty).When(x => x.BranchId.HasValue).WithMessage(HolidayMessages.BranchNotFound);
        RuleFor(x => x.Description).MaximumLength(HolidayLimits.DescriptionMaxLength).WithMessage(HolidayMessages.DescriptionTooLong);
    }
}

/// <summary>Checks <see cref="CreateHolidayCommand"/>.</summary>
public class CreateHolidayCommandValidator : HolidayFieldsValidator<CreateHolidayCommand>;

/// <summary>Checks <see cref="UpdateHolidayCommand"/>.</summary>
public class UpdateHolidayCommandValidator : HolidayFieldsValidator<UpdateHolidayCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateHolidayCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(HolidayMessages.ValidIdIsRequired);
    }
}

/// <summary>Checks one holiday of an import.</summary>
public class HolidayRequestValidator : HolidayFieldsValidator<HolidayRequest>;

/// <summary>Checks <see cref="ImportHolidaysCommand"/>.</summary>
public class ImportHolidaysCommandValidator : AbstractValidator<ImportHolidaysCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ImportHolidaysCommandValidator()
    {
        RuleFor(x => x.Holidays).NotEmpty().WithMessage(HolidayMessages.ImportEmpty)
            .Must(h => h == null || h.Count <= HolidayLimits.MaxImport).WithMessage(HolidayMessages.ImportTooLong);
        RuleForEach(x => x.Holidays).SetValidator(new HolidayRequestValidator());
    }
}

/// <summary>Checks <see cref="UpdateWeeklyOffCommand"/>.</summary>
public class UpdateWeeklyOffCommandValidator : AbstractValidator<UpdateWeeklyOffCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateWeeklyOffCommandValidator()
    {
        RuleFor(x => x.Days).NotEmpty().WithMessage(HolidayMessages.WeeklyOffDaysRequired)
            .Must(d => d == null || d.Count <= HolidayLimits.MaxWeeklyOffDays).WithMessage(HolidayMessages.WeeklyOffDaysTooMany)
            .Must(d => d == null || d.Distinct().Count() == d.Count).WithMessage(HolidayMessages.WeeklyOffDaysRepeated);
        RuleForEach(x => x.Days).IsInEnum().WithMessage(HolidayMessages.WeeklyOffDayInvalid);
        RuleFor(x => x.AlternateSaturdays).Must((c, alt) => !alt || c.Days == null || !c.Days.Contains(DayOfWeek.Saturday))
            .WithMessage(HolidayMessages.AlternateSaturdayWithSaturday);
    }
}

/// <summary>Checks the year asked for.</summary>
public class GetHolidaysQueryValidator : AbstractValidator<Queries.GetHolidaysQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetHolidaysQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(HolidayLimits.MinYear, HolidayLimits.MaxYear).WithMessage(HolidayMessages.YearOutOfRange);
        RuleFor(x => x.BranchId).NotEqual(Guid.Empty).When(x => x.BranchId.HasValue).WithMessage(HolidayMessages.BranchNotFound);
    }
}
