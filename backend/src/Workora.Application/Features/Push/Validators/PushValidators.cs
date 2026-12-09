using FluentValidation;
using Workora.Application.Features.Push.Commands;
using Workora.Application.Features.Push.Common;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Push.Validators;

public class SubscribePushCommandValidator : AbstractValidator<SubscribePushCommand>
{
    public SubscribePushCommandValidator()
    {
        RuleFor(x => x.Endpoint).NotEmpty().WithMessage(PushMessages.EndpointRequired)
            .MaximumLength(PushLimits.EndpointMaxLength).WithMessage(PushMessages.EndpointNotAllowed);
        RuleFor(x => x.P256dh).Must((x, _) => PushKeys.Valid(x.P256dh, x.Auth)).WithMessage(PushMessages.KeysInvalid);
        RuleFor(x => x.Label).MaximumLength(PushLimits.LabelMaxLength).WithMessage(PushMessages.LabelTooLong);
    }
}

public class UnsubscribePushCommandValidator : AbstractValidator<UnsubscribePushCommand>
{
    public UnsubscribePushCommandValidator()
    {
        RuleFor(x => x.Endpoint).NotEmpty().WithMessage(PushMessages.EndpointRequired)
            .MaximumLength(PushLimits.EndpointMaxLength).WithMessage(PushMessages.EndpointNotAllowed);
    }
}

public class RemovePushDeviceCommandValidator : AbstractValidator<RemovePushDeviceCommand>
{
    public RemovePushDeviceCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PushMessages.NotFound);
    }
}
