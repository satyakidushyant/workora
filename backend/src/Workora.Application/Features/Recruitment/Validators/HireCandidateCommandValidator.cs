using FluentValidation;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="HireCandidateCommand"/>.</summary>
public class HireCandidateCommandValidator : AbstractValidator<HireCandidateCommand>
{
    /// <summary>Initializes a new instance of the <see cref="HireCandidateCommandValidator"/> class.</summary>
    public HireCandidateCommandValidator()
    {
        RuleFor(x => x.BranchId).GreaterThan(0).WithMessage(EmployeeMessages.ValidBranchIDIsRequired);
        RuleFor(x => x.EmploymentType).IsInEnum().When(x => x.EmploymentType.HasValue);
        RuleFor(x => x.NationalId).NotEmpty().WithMessage(EmployeeMessages.NationalIDIsRequired).MaximumLength(50);
        RuleFor(x => x.DateOfBirth).NotEqual(default(DateOnly)).WithMessage(RecruitmentMessages.DateOfBirthIsRequired);
        RuleFor(x => x.Gender).IsInEnum();
        RuleFor(x => x.MaritalStatus).IsInEnum();
        RuleFor(x => x.Address).MaximumLength(500);
    }
}
