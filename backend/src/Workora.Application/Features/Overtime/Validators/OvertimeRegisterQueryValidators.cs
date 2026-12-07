using FluentValidation;
using Workora.Application.Features.Overtime.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Overtime.Validators;

/// <summary>Validates <see cref="GetOvertimeRegisterQuery"/>.</summary>
public class GetOvertimeRegisterQueryValidator : AbstractValidator<GetOvertimeRegisterQuery>
{
    /// <summary>Initializes validation rules.</summary>
    public GetOvertimeRegisterQueryValidator()
    {
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage(OvertimeMessages.ChooseRegisterMonth);
        RuleFor(x => x.Year).InclusiveBetween(OvertimeLimits.RegisterMinYear, OvertimeLimits.RegisterMaxYear).WithMessage(OvertimeMessages.ChooseRegisterYear);
    }
}

/// <summary>Validates <see cref="ExportOvertimeRegisterQuery"/>.</summary>
public class ExportOvertimeRegisterQueryValidator : AbstractValidator<ExportOvertimeRegisterQuery>
{
    /// <summary>Initializes validation rules.</summary>
    public ExportOvertimeRegisterQueryValidator()
    {
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage(OvertimeMessages.ChooseRegisterMonth);
        RuleFor(x => x.Year).InclusiveBetween(OvertimeLimits.RegisterMinYear, OvertimeLimits.RegisterMaxYear).WithMessage(OvertimeMessages.ChooseRegisterYear);
    }
}
