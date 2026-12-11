using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="UpdateOfferCommand"/>.</summary>
public class UpdateOfferCommandValidator : AbstractValidator<UpdateOfferCommand>
{
    /// <summary>Initializes a new instance of the <see cref="UpdateOfferCommandValidator"/> class.</summary>
    /// <param name="ids">Looks the designation uuid up.</param>
    public UpdateOfferCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.DesignationId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(RecruitmentMessages.ChooseDesignation)
            .MustAsync(ids.ExistsAsync<Designation>).WithMessage(ReferenceMessages.DesignationNotFound);
        RuleFor(x => x.OfferedSalary).GreaterThan(0).WithMessage(RecruitmentMessages.OfferedSalaryMustBeGreaterThan);
        RuleFor(x => x.JoiningDate).NotEqual(default(DateOnly)).WithMessage(RecruitmentMessages.JoiningDateCannotBeInPast);
        RuleFor(x => x.Notes).MaximumLength(2000).WithMessage(RecruitmentMessages.TextTooLong);
    }
}
