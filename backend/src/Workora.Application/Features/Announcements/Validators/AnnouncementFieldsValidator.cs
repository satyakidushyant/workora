using FluentValidation;
using Workora.Application.Features.Announcements.Common;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Announcements.Validators;

/// <summary>Rules every announcement meets.</summary>
/// <typeparam name="T">The command.</typeparam>
public abstract class AnnouncementFieldsValidator<T> : AbstractValidator<T> where T : IAnnouncementFields
{
    /// <summary>Initializes the rules.</summary>
    protected AnnouncementFieldsValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage(AnnouncementMessages.TitleRequired);
        RuleFor(x => x.Title).Must(t => t.Trim().Length is >= AnnouncementLimits.TitleMinLength and <= AnnouncementLimits.TitleMaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Title))
            .WithMessage(string.Format(AnnouncementMessages.TitleLengthFormat, AnnouncementLimits.TitleMinLength, AnnouncementLimits.TitleMaxLength));
        RuleFor(x => x.Body).NotEmpty().WithMessage(AnnouncementMessages.BodyRequired);
        RuleFor(x => x.Body).Must(b => b.Trim().Length <= AnnouncementLimits.BodyMaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Body))
            .WithMessage(string.Format(AnnouncementMessages.BodyTooLongFormat, AnnouncementLimits.BodyMaxLength));
        RuleFor(x => x.BranchId).NotEqual(Guid.Empty).When(x => x.BranchId.HasValue).WithMessage(AnnouncementMessages.BranchNotFound);
        RuleFor(x => x.StartsOn).Must(InRange)
            .WithMessage(string.Format(AnnouncementMessages.StartsOnInvalidFormat, AnnouncementLimits.MinYear, AnnouncementLimits.MaxYear));
        RuleFor(x => x.EndsOn).Must(d => InRange(d!.Value)).When(x => x.EndsOn.HasValue)
            .WithMessage(string.Format(AnnouncementMessages.EndsOnInvalidFormat, AnnouncementLimits.MinYear, AnnouncementLimits.MaxYear));
        RuleFor(x => x.EndsOn).Must((x, end) => end!.Value >= x.StartsOn).When(x => x.EndsOn.HasValue)
            .WithMessage(AnnouncementMessages.EndsBeforeStart);
    }

    private static bool InRange(DateOnly date) => date.Year is >= AnnouncementLimits.MinYear and <= AnnouncementLimits.MaxYear;
}
