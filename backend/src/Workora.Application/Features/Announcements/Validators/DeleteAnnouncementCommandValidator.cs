using FluentValidation;
using Workora.Application.Features.Announcements.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Announcements.Validators;

/// <summary>Validates <see cref="DeleteAnnouncementCommand"/>.</summary>
public class DeleteAnnouncementCommandValidator : AbstractValidator<DeleteAnnouncementCommand>
{
    /// <summary>Initializes a new instance of the <see cref="DeleteAnnouncementCommandValidator"/> class.</summary>
    public DeleteAnnouncementCommandValidator()
    {
        RuleFor(x => x.Uuid).NotEmpty().WithMessage(AnnouncementMessages.NotFound);
    }
}
