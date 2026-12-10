using FluentValidation;
using Workora.Application.Features.Support.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Support.Validators;

/// <summary>Validates <see cref="CreateSupportHandoffCommand"/>.</summary>
public sealed class CreateSupportHandoffCommandValidator : AbstractValidator<CreateSupportHandoffCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateSupportHandoffCommandValidator"/> class.
    /// </summary>
    public CreateSupportHandoffCommandValidator()
    {
        RuleFor(x => x.TenantUuid).NotEmpty().WithMessage(PlatformMessages.OrganizationNotFound);
        RuleFor(x => x.Reason)
            .Cascade(CascadeMode.Stop)
            .Must(r => !string.IsNullOrWhiteSpace(r)).WithMessage(SupportMessages.ReasonRequired)
            .Must(r => r.Trim().Length >= SupportLimits.ReasonMinLength).WithMessage(SupportMessages.ReasonTooShort)
            .Must(r => r.Trim().Length <= SupportLimits.ReasonMaxLength).WithMessage(SupportMessages.ReasonTooLong)
            // Sent as an HTTP header on every request, so control characters are refused.
            .Must(r => !r.Any(char.IsControl)).WithMessage(SupportMessages.ReasonRequired);
    }
}

/// <summary>Validates <see cref="ExchangeSupportHandoffCommand"/>.</summary>
public sealed class ExchangeSupportHandoffCommandValidator : AbstractValidator<ExchangeSupportHandoffCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExchangeSupportHandoffCommandValidator"/> class.
    /// </summary>
    public ExchangeSupportHandoffCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage(SupportMessages.CodeRequired).MaximumLength(200);
    }
}
