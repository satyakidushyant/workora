using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Auditing;
using Workora.Persistence.Security;
using Xunit;

namespace Workora.ArchitectureTests;

/// <summary>Bank and identity numbers are encrypted in the database (FR-13.3, NFR-DATA.2).</summary>
public class FieldEncryptionTests
{
    private static readonly string Key = FieldCipher.GenerateKey();
    private static readonly FieldCipher Cipher = FieldCipher.Create(Key);

    // The numbers of a company (its own PAN and registrations) are printed on every payslip and are not personal.
    private static readonly Regex Private = new("^(NationalId|Pan|PanNumber|Uan|EsicNumber|Aadhaar\\w*|\\w*AccountNumber|Ifsc\\w*|SwiftCode)$");

    [Fact]
    public void A_value_comes_back_and_does_not_show()
    {
        foreach (var value in new[] { "ABCDE1234F", "", "अ-१२३", "enc:odd", new string('9', 100) })
        {
            var stored = Cipher.Encrypt("Employee.Pan", value);
            stored.Should().StartWith(Cipher.CurrentPrefix);
            if (value.Length > 3) stored.Should().NotContain(value);
            Cipher.Decrypt("Employee.Pan", stored).Should().Be(value);
        }
    }

    [Fact]
    public void Equal_numbers_of_a_field_match_and_other_fields_do_not()
    {
        Cipher.Encrypt("Employee.Pan", "X1").Should().Be(FieldCipher.Create(Key).Encrypt("Employee.Pan", "X1"));
        Cipher.Encrypt("Employee.Pan", "X1").Should().NotBe(Cipher.Encrypt("Employee.Pan", "X2"));
        Cipher.Encrypt("Employee.Pan", "X1").Should().NotBe(Cipher.Encrypt("Employee.NationalId", "X1"));
    }

    [Fact]
    public void A_value_moved_to_another_field_or_changed_is_refused()
    {
        var stored = Cipher.Encrypt("Employee.Pan", "ABCDE1234F");
        var body = stored[Cipher.CurrentPrefix.Length..];

        Refused(() => Cipher.Decrypt("Employee.Uan", stored), FieldEncryptionMessages.Damaged);
        Refused(() => Cipher.Decrypt("Employee.Pan", Cipher.CurrentPrefix + (body[0] == 'A' ? 'B' : 'A') + body[1..]), FieldEncryptionMessages.Damaged);
        Refused(() => Cipher.Decrypt("Employee.Pan", Cipher.CurrentPrefix + "AAAA"), FieldEncryptionMessages.Damaged);
        Refused(() => Cipher.Decrypt("Employee.Pan", "enc:"), FieldEncryptionMessages.WrongKey);
    }

    [Fact]
    public void Another_key_cannot_read_it_unless_it_is_the_previous_one()
    {
        var stored = Cipher.Encrypt("Employee.Pan", "ABCDE1234F");
        var next = FieldCipher.GenerateKey();

        Refused(() => FieldCipher.Create(next).Decrypt("Employee.Pan", stored), FieldEncryptionMessages.WrongKey);

        var changing = FieldCipher.Create(next, Key);
        changing.Decrypt("Employee.Pan", stored).Should().Be("ABCDE1234F");
        changing.Encrypt("Employee.Pan", "ABCDE1234F").Should().NotBe(stored);
    }

    [Fact]
    public void A_missing_or_malformed_key_is_refused_without_repeating_it()
    {
        Refused(() => FieldCipher.Create(" "), FieldEncryptionMessages.KeyMissing);
        foreach (var bad in new[] { "short", Convert.ToBase64String(new byte[16]), Convert.ToBase64String(new byte[33]), Convert.ToBase64String(new byte[64]) })
            Refused(() => FieldCipher.Create(bad), FieldEncryptionMessages.KeyMalformed);
    }

    [Fact]
    public void A_context_without_a_key_is_refused()
    {
        var options = new DbContextOptionsBuilder<Persistence.AppDbContext>().UseNpgsql("Host=localhost;Database=model_only").Options;
        Refused(() => new Persistence.AppDbContext(options, null!), FieldEncryptionMessages.KeyMissing);
    }

    [Fact]
    public void Every_private_number_in_the_database_is_encrypted_and_masked_in_the_audit_trail()
    {
        using var db = TenancyArchitectureTests.CreateContext();
        var stored = db.Model.GetEntityTypes().SelectMany(t => t.GetProperties()).Where(p => p.ClrType == typeof(string)).ToList();

        stored.Where(p => Private.IsMatch(p.Name)).Select(p => (p.DeclaringType.ClrType, p.Name))
            .Where(p => !EncryptedFields.All.TryGetValue(p.ClrType, out var fields) || !fields.Contains(p.Name)).Should().BeEmpty();

        EncryptedFields.Columns(db.Model).Should().HaveCount(7);
        EncryptedFields.All.SelectMany(f => f.Value).Should().OnlyContain(f => AuditRules.IsSecret(f));
        stored.Where(p => EncryptedFields.All.TryGetValue(p.DeclaringType.ClrType, out var fields) && fields.Contains(p.Name))
            .Should().OnlyContain(p => p.GetValueConverter() != null && p.GetMaxLength() == EncryptedFields.MaxStoredLength);
    }

    [Fact]
    public void The_longest_values_fit_the_columns() =>
        Cipher.Encrypt("EmployeeBankDetail.AccountNumber", new string('\u20b9', 100)).Length.Should().BeLessThanOrEqualTo(EncryptedFields.MaxStoredLength);

    [Fact]
    public void Old_audit_entries_keep_everything_but_the_numbers()
    {
        FieldEncryptionUpgrade.Mask("""{"FirstName":"Ann","NationalId":"P1","Uan":null}""", ["NationalId", "Uan"])
            .Should().Be("""{"FirstName":"Ann","NationalId":"***","Uan":null}""");
        FieldEncryptionUpgrade.Mask(null, ["NationalId"]).Should().BeNull();
    }

    private static void Refused(Action act, string message) => act.Should().Throw<FieldEncryptionException>().WithMessage(message);
}
