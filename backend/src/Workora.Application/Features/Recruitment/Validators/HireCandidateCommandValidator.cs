using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Recruitment.Validators;

/// <summary>Validates <see cref="HireCandidateCommand"/>.</summary>
public class HireCandidateCommandValidator : AbstractValidator<HireCandidateCommand>
{
    /// <summary>Initializes a new instance of the <see cref="HireCandidateCommandValidator"/> class.</summary>
    /// <param name="ids">Looks the branch uuid up.</param>
    public HireCandidateCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.BranchId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmployeeMessages.ValidBranchIDIsRequired)
            .MustAsync(ids.ExistsAsync<Branch>).WithMessage(ReferenceMessages.BranchNotFound);
        RuleFor(x => x.ManagerId).MustAsync(ids.ExistsAsync<Employee>).WithMessage(ReferenceMessages.EmployeeNotFound);
        RuleFor(x => x.EmploymentType).IsInEnum().When(x => x.EmploymentType.HasValue);
        RuleFor(x => x.NationalId).NotEmpty().WithMessage(EmployeeMessages.NationalIDIsRequired).MaximumLength(50);
        RuleFor(x => x.DateOfBirth).NotEqual(default(DateOnly)).WithMessage(RecruitmentMessages.DateOfBirthIsRequired);
        RuleFor(x => x.Gender).IsInEnum();
        RuleFor(x => x.MaritalStatus).IsInEnum();
        RuleFor(x => x.Address).MaximumLength(500);
    }
}
