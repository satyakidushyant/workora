using Workora.Application.Features.Announcements.Commands;

namespace Workora.Application.Features.Announcements.Validators;

/// <summary>Validates <see cref="CreateAnnouncementCommand"/>.</summary>
public class CreateAnnouncementCommandValidator : AnnouncementFieldsValidator<CreateAnnouncementCommand>;
