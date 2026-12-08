using FluentValidation;
using Workora.Application.Features.Emails.Commands;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.Emails.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Emails.Validators;

/// <summary>Checks <see cref="UpdateEmailSettingsCommand"/>.</summary>
public class UpdateEmailSettingsCommandValidator : AbstractValidator<UpdateEmailSettingsCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateEmailSettingsCommandValidator()
    {
        RuleFor(x => x.FromName).MaximumLength(EmailLimits.NameMaxLength).WithMessage(EmailMessages.FromNameTooLong);
        RuleFor(x => x.ReplyTo).EmailAddress().WithMessage(EmailMessages.ReplyToInvalid)
            .MaximumLength(EmailLimits.AddressMaxLength).WithMessage(EmailMessages.ReplyToInvalid)
            .When(x => !string.IsNullOrWhiteSpace(x.ReplyTo));
    }
}

/// <summary>Rules of company wording shared by saving and previewing.</summary>
internal static class WordingRules
{
    public static void Apply<T>(AbstractValidator<T> v, Func<T, Workora.Domain.Enums.EmailKind> kind, System.Linq.Expressions.Expression<Func<T, string>> subject,
        System.Linq.Expressions.Expression<Func<T, string>> body)
    {
        v.RuleFor(x => kind(x)).Must(k => EmailTemplateCatalog.All.Any(d => d.Kind == k && d.Editable))
            .WithName("kind").WithMessage(EmailMessages.TemplateNotEditable);
        v.RuleFor(subject).NotEmpty().WithMessage(EmailMessages.SubjectRequired)
            .MaximumLength(EmailLimits.TemplateSubjectMaxLength).WithMessage(EmailMessages.SubjectTooLong);
        v.RuleFor(body).NotEmpty().WithMessage(EmailMessages.BodyRequired)
            .MaximumLength(EmailLimits.TemplateBodyMaxLength).WithMessage(EmailMessages.BodyTooLong);
        var s = subject.Compile();
        var b = body.Compile();
        v.RuleFor(x => x).Custom((x, ctx) =>
        {
            var definition = EmailTemplateCatalog.All.FirstOrDefault(d => d.Kind == kind(x) && d.Editable);
            if (definition == null) return;
            var unknown = EmailTemplateCatalog.UnknownPlaceholders(definition, s(x) + "\n" + b(x));
            if (unknown.Count > 0)
                ctx.AddFailure("body", string.Format(EmailMessages.UnknownPlaceholdersFormat, string.Join(", ", unknown.Select(p => "{{" + p + "}}"))));
            if (definition.NeedsLink && !EmailTemplateCatalog.Uses(b(x), "link")) ctx.AddFailure("body", EmailMessages.LinkRequired);
        });
    }
}

/// <summary>Checks <see cref="UpdateEmailTemplateCommand"/>.</summary>
public class UpdateEmailTemplateCommandValidator : AbstractValidator<UpdateEmailTemplateCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateEmailTemplateCommandValidator() => WordingRules.Apply(this, x => x.Kind, x => x.Subject, x => x.Body);
}

/// <summary>Checks <see cref="PreviewEmailTemplateCommand"/>.</summary>
public class PreviewEmailTemplateCommandValidator : AbstractValidator<PreviewEmailTemplateCommand>
{
    /// <summary>Initializes the rules.</summary>
    public PreviewEmailTemplateCommandValidator() => WordingRules.Apply(this, x => x.Kind, x => x.Subject, x => x.Body);
}

/// <summary>Checks <see cref="ResetEmailTemplateCommand"/>.</summary>
public class ResetEmailTemplateCommandValidator : AbstractValidator<ResetEmailTemplateCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ResetEmailTemplateCommandValidator()
    {
        RuleFor(x => x.Kind).Must(k => EmailTemplateCatalog.All.Any(d => d.Kind == k && d.Editable)).WithMessage(EmailMessages.TemplateNotEditable);
    }
}

/// <summary>Checks <see cref="RetryEmailCommand"/>.</summary>
public class RetryEmailCommandValidator : AbstractValidator<RetryEmailCommand>
{
    /// <summary>Initializes the rules.</summary>
    public RetryEmailCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(EmailMessages.NotFound);
    }
}

/// <summary>Checks <see cref="GetEmailsQuery"/>.</summary>
public class GetEmailsQueryValidator : AbstractValidator<GetEmailsQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetEmailsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue).WithMessage(EmailMessages.StatusInvalid);
        RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(EmailMessages.PageInvalid);
        RuleFor(x => x.PageSize).InclusiveBetween(1, EmailLimits.MaxPageSize).WithMessage(EmailMessages.PageInvalid);
    }
}
