using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="MoveOfferCommand"/>.</summary>
public class MoveOfferCommandValidator : AbstractValidator<MoveOfferCommand>
{
    /// <summary>Initializes a new instance of the <see cref="MoveOfferCommandValidator"/> class.</summary>
    public MoveOfferCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
    }
}
