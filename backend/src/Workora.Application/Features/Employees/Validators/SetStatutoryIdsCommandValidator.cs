using System.Text.RegularExpressions;
using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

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
            .WithMessage(EmployeeMessages.PANIs10CharactersLikeAbcde1234f);
        RuleFor(x => x.Uan)
            .Must(v => Matches(v, "^[0-9]{12}$"))
            .WithMessage(EmployeeMessages.UANIs12Digits);
        RuleFor(x => x.EsicNumber)
            .Must(v => Matches(v, "^([0-9]{10}|[0-9]{17})$"))
            .WithMessage(EmployeeMessages.ESICNumberIs10DigitsOr);
    }

    private static bool Matches(string? value, string pattern)
    {
        var normalized = SetStatutoryIdsCommand.Normalize(value);
        return normalized == null || Regex.IsMatch(normalized, pattern);
    }
}
