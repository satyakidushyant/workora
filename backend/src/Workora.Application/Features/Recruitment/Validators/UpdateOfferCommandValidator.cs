using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="UpdateOfferCommand"/>.</summary>
public class UpdateOfferCommandValidator : AbstractValidator<UpdateOfferCommand>
{
    /// <summary>Initializes a new instance of the <see cref="UpdateOfferCommandValidator"/> class.</summary>
    public UpdateOfferCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.DesignationId).GreaterThan(0).WithMessage(RecruitmentMessages.ChooseDesignation);
        RuleFor(x => x.OfferedSalary).GreaterThan(0).WithMessage(RecruitmentMessages.OfferedSalaryMustBeGreaterThan);
        RuleFor(x => x.JoiningDate).NotEqual(default(DateOnly)).WithMessage(RecruitmentMessages.JoiningDateCannotBeInPast);
        RuleFor(x => x.Notes).MaximumLength(2000).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
