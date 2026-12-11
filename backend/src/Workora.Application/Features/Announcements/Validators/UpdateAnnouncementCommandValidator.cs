using FluentValidation;
using Workora.Application.Features.Announcements.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Announcements.Validators;

/// <summary>Validates <see cref="UpdateAnnouncementCommand"/>.</summary>
public class UpdateAnnouncementCommandValidator : AnnouncementFieldsValidator<UpdateAnnouncementCommand>
{
    /// <summary>Initializes a new instance of the <see cref="UpdateAnnouncementCommandValidator"/> class.</summary>
    public UpdateAnnouncementCommandValidator()
    {
        RuleFor(x => x.Uuid).NotEmpty().WithMessage(AnnouncementMessages.NotFound);
    }
}
