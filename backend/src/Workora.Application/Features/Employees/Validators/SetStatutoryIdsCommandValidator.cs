using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Employees.Commands;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validates <see cref="SetStatutoryIdsCommand"/>.
/// </summary>
public class SetStatutoryIdsCommandValidator : AbstractValidator<SetStatutoryIdsCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public SetStatutoryIdsCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0);
        RuleFor(x => x.Pan)
            .Must(v => Matches(v, "^[A-Z]{5}[0-9]{4}[A-Z]$"))
            .WithMessage("PAN is 10 characters, like ABCDE1234F.");
        RuleFor(x => x.Uan)
            .Must(v => Matches(v, "^[0-9]{12}$"))
            .WithMessage("UAN is 12 digits.");
        RuleFor(x => x.EsicNumber)
            .Must(v => Matches(v, "^([0-9]{10}|[0-9]{17})$"))
            .WithMessage("ESIC number is 10 digits (or the 17-digit insurance number).");
    }

    private static bool Matches(string? value, string pattern)
    {
        var normalized = SetStatutoryIdsCommand.Normalize(value);
        return normalized == null || Regex.IsMatch(normalized, pattern);
    }
}
