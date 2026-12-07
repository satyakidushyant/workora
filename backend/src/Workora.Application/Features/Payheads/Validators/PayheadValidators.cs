using FluentValidation;
using Workora.Application.Features.Payheads.Commands;
using Workora.Application.Features.Payheads.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payheads.Validators;

/// <summary>Rules of a payhead's fields.</summary>
public abstract class PayheadFieldsValidator<T> : AbstractValidator<T> where T : IPayheadFields
{
    /// <summary>Initializes the rules.</summary>
    protected PayheadFieldsValidator()
    {
        RuleFor(x => x.Code).Custom((code, ctx) =>
        {
            var problem = PayheadRules.CodeProblem(code);
            if (problem != null) ctx.AddFailure(problem);
        });
        RuleFor(x => x.Name).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage(PayheadMessages.EnterName)
            .MaximumLength(PayheadLimits.MaxNameLength).WithMessage(PayheadMessages.NameTooLong);
        RuleFor(x => x.Type).IsInEnum().WithMessage(PayheadMessages.ChooseType);
        RuleFor(x => x.Category).IsInEnum().WithMessage(PayheadMessages.ChooseCategory);
        RuleFor(x => x.CalculationType).IsInEnum().WithMessage(PayheadMessages.ChooseCalculation);
        RuleFor(x => x.DefaultValue).GreaterThanOrEqualTo(0).WithMessage(PayheadMessages.ZeroOrMore)
            .LessThanOrEqualTo(PayheadLimits.MaxAmount).WithMessage(PayheadMessages.AmountTooLarge);
        RuleFor(x => x.Formula).Custom((formula, ctx) =>
        {
            // Syntax only here; the handler checks the names against the company's payheads.
            try { PayFormula.Parse(formula); }
            catch (PayFormulaException e) { ctx.AddFailure(e.Message); }
        }).When(x => x.CalculationType == CalculationType.Formula);
        RuleFor(x => x.DefaultValue).LessThanOrEqualTo(PayheadLimits.MaxPercent)
            .When(x => x.CalculationType is CalculationType.PercentageOfBasic or CalculationType.PercentageOfGross)
            .WithMessage(PayheadMessages.PercentTooLarge);
    }
}

/// <summary>Checks <see cref="CreatePayheadCommand"/>.</summary>
public class CreatePayheadCommandValidator : PayheadFieldsValidator<CreatePayheadCommand>;

/// <summary>Checks <see cref="UpdatePayheadCommand"/>.</summary>
public class UpdatePayheadCommandValidator : PayheadFieldsValidator<UpdatePayheadCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdatePayheadCommandValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage(PayheadMessages.ValidIdRequired);
}

/// <summary>Checks <see cref="SetPayheadActiveCommand"/>.</summary>
public class SetPayheadActiveCommandValidator : AbstractValidator<SetPayheadActiveCommand>
{
    /// <summary>Initializes the rules.</summary>
    public SetPayheadActiveCommandValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage(PayheadMessages.ValidIdRequired);
}

/// <summary>Checks <see cref="DeletePayheadCommand"/>.</summary>
public class DeletePayheadCommandValidator : AbstractValidator<DeletePayheadCommand>
{
    /// <summary>Initializes the rules.</summary>
    public DeletePayheadCommandValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage(PayheadMessages.ValidIdRequired);
}
