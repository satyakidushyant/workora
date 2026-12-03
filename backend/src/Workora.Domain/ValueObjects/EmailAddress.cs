using System.Text.RegularExpressions;
using Workora.Domain.Common;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.ValueObjects;

public class EmailAddress : ValueObject
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Value { get; private set; }

    private EmailAddress() { Value = string.Empty; } // Required for EF Core

    private EmailAddress(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(ValidationMessages.EmailAddressCannotBeEmpty, nameof(value));
        }

        if (!EmailRegex.IsMatch(value))
        {
            throw new ArgumentException(ValidationMessages.InvalidEmailAddressFormat, nameof(value));
        }

        Value = value;
    }

    public static EmailAddress Create(string value)
    {
        return new EmailAddress(value);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
