using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="CreateOfferCommand"/>.</summary>
public class CreateOfferCommandValidator : AbstractValidator<CreateOfferCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CreateOfferCommandValidator"/> class.</summary>
    public CreateOfferCommandValidator()
    {
        RuleFor(x => x.CandidateId).GreaterThan(0);
        RuleFor(x => x.DesignationId).GreaterThan(0).WithMessage(RecruitmentMessages.ChooseDesignation);
        RuleFor(x => x.OfferedSalary).GreaterThan(0).WithMessage(RecruitmentMessages.OfferedSalaryMustBeGreaterThan);
        RuleFor(x => x.JoiningDate).NotEqual(default(DateOnly)).WithMessage(RecruitmentMessages.JoiningDateCannotBeInPast);
        RuleFor(x => x.Notes).MaximumLength(2000).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
