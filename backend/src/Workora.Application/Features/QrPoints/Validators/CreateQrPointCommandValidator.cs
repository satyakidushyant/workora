using FluentValidation;
using Workora.Application.Features.QrPoints.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.QrPoints.Validators;

/// <summary>Validates <see cref="CreateQrPointCommand"/>.</summary>
public class CreateQrPointCommandValidator : AbstractValidator<CreateQrPointCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CreateQrPointCommandValidator"/> class.</summary>
    public CreateQrPointCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage(QrPointMessages.NameRequired);
        RuleFor(x => x.Name).Must(n => n.Trim().Length is >= QrPointLimits.NameMinLength and <= QrPointLimits.NameMaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Name))
            .WithMessage(string.Format(QrPointMessages.NameLengthFormat, QrPointLimits.NameMinLength, QrPointLimits.NameMaxLength));
        RuleFor(x => x.BranchId).NotEqual(Guid.Empty).When(x => x.BranchId.HasValue).WithMessage(QrPointMessages.BranchNotFound);
    }
}
