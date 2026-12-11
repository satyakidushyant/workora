using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="CreateOfferCommand"/>.</summary>
public class CreateOfferCommandValidator : AbstractValidator<CreateOfferCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CreateOfferCommandValidator"/> class.</summary>
    /// <param name="ids">Looks the designation uuid up.</param>
    public CreateOfferCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.CandidateId).GreaterThan(0);
        RuleFor(x => x.DesignationId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(RecruitmentMessages.ChooseDesignation)
            .MustAsync(ids.ExistsAsync<Designation>).WithMessage(ReferenceMessages.DesignationNotFound);
        RuleFor(x => x.OfferedSalary).GreaterThan(0).WithMessage(RecruitmentMessages.OfferedSalaryMustBeGreaterThan);
        RuleFor(x => x.JoiningDate).NotEqual(default(DateOnly)).WithMessage(RecruitmentMessages.JoiningDateCannotBeInPast);
        RuleFor(x => x.Notes).MaximumLength(2000).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
