using FluentValidation;
using Workora.Application.Features.FinancialYears.Commands;
using Workora.Application.Features.FinancialYears.Common;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FinancialYears.Validators;

/// <summary>Rules of a financial year's fields.</summary>
public abstract class FinancialYearFieldsValidator<T> : AbstractValidator<T> where T : IFinancialYearFields
{
    /// <summary>Initializes the rules.</summary>
    protected FinancialYearFieldsValidator()
    {
        RuleFor(x => x.Name).MaximumLength(FinancialYearLimits.MaxNameLength).WithMessage(FinancialYearMessages.NameTooLong);
        RuleFor(x => x.StartDate).Must(d => d.Day == 1).WithMessage(FinancialYearMessages.StartFirstOfMonth);
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate).WithMessage(FinancialYearMessages.EndAfterStart)
            .Must(d => d.Day == DateTime.DaysInMonth(d.Year, d.Month)).WithMessage(FinancialYearMessages.EndLastOfMonth)
            .Must((x, d) => FinancialYearRules.Months(x.StartDate, d) <= FinancialYearLimits.MaxMonths).WithMessage(FinancialYearMessages.TooLong);
    }
}

/// <summary>Checks <see cref="CreateFinancialYearCommand"/>.</summary>
public class CreateFinancialYearCommandValidator : FinancialYearFieldsValidator<CreateFinancialYearCommand>;

/// <summary>Checks <see cref="UpdateFinancialYearCommand"/>.</summary>
public class UpdateFinancialYearCommandValidator : FinancialYearFieldsValidator<UpdateFinancialYearCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateFinancialYearCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(FinancialYearMessages.ValidIdRequired);
    }
}

/// <summary>Checks <see cref="MakeFinancialYearCurrentCommand"/>.</summary>
public class MakeFinancialYearCurrentCommandValidator : AbstractValidator<MakeFinancialYearCurrentCommand>
{
    /// <summary>Initializes the rules.</summary>
    public MakeFinancialYearCurrentCommandValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage(FinancialYearMessages.ValidIdRequired);
}

/// <summary>Checks <see cref="CloseFinancialYearCommand"/>.</summary>
public class CloseFinancialYearCommandValidator : AbstractValidator<CloseFinancialYearCommand>
{
    /// <summary>Initializes the rules.</summary>
    public CloseFinancialYearCommandValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage(FinancialYearMessages.ValidIdRequired);
}

/// <summary>Checks <see cref="ReopenFinancialYearCommand"/>.</summary>
public class ReopenFinancialYearCommandValidator : AbstractValidator<ReopenFinancialYearCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReopenFinancialYearCommandValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage(FinancialYearMessages.ValidIdRequired);
}

/// <summary>Checks <see cref="DeleteFinancialYearCommand"/>.</summary>
public class DeleteFinancialYearCommandValidator : AbstractValidator<DeleteFinancialYearCommand>
{
    /// <summary>Initializes the rules.</summary>
    public DeleteFinancialYearCommandValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage(FinancialYearMessages.ValidIdRequired);
}
