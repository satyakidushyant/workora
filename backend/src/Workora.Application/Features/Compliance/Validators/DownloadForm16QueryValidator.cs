using FluentValidation;
using Workora.Application.Features.Compliance.Queries;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Compliance.Validators;

/// <summary>Validates <see cref="DownloadForm16Query"/>.</summary>
public class DownloadForm16QueryValidator : AbstractValidator<DownloadForm16Query>
{
    /// <summary>Initializes a new instance of the <see cref="DownloadForm16QueryValidator"/> class.</summary>
    public DownloadForm16QueryValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).When(x => x.EmployeeId.HasValue).WithMessage(EmployeeMessages.NotFound);
        RuleFor(x => x.FinancialYear).InclusiveBetween(2000, 2100).When(x => x.FinancialYear.HasValue).WithMessage(ComplianceMessages.Form16NoPayroll);
    }
}
