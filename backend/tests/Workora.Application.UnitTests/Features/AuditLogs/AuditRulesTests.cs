using FluentAssertions;
using Workora.Application.Common.Auditing;
using Workora.Shared.Constants.Domain;
using Xunit;

namespace Workora.Application.UnitTests.Features.AuditLogs;

public class AuditRulesTests
{
    private enum Sample { FirstValue }

    [Theory]
    [InlineData("PasswordHash")]
    [InlineData("ApiKey")]
    [InlineData("RefreshTokenHash")]
    [InlineData("ClientSecret")]
    [InlineData("PanNumber")]
    [InlineData("AadhaarNumber")]
    [InlineData("BankAccountNumber")]
    [InlineData("Otp")]
    [InlineData("NationalId")]
    [InlineData("Uan")]
    [InlineData("EsicNumber")]
    [InlineData("BranchCode")]
    public void Secret_fields_are_masked(string field)
    {
        AuditRules.IsSecret(field).Should().BeTrue();
        AuditRules.Value(field, "abc").Should().Be(AuditLimits.Masked);
    }

    [Theory]
    [InlineData("FirstName")]
    [InlineData("Department")]
    [InlineData("Panel")]
    [InlineData("CompanyId")]
    public void Ordinary_fields_are_not_secret(string field) => AuditRules.IsSecret(field).Should().BeFalse();

    [Fact]
    public void Unset_secrets_stay_empty() => AuditRules.Value("PasswordHash", null).Should().BeNull();

    [Theory]
    [InlineData("Employee", "Id", true)]
    [InlineData("Employee", "UpdatedAt", true)]
    [InlineData("Employee", "TenantId", true)]
    [InlineData("User", "FailedLoginAttempts", false)]
    [InlineData("User", "LockoutEnd", false)]
    [InlineData("User", "SecurityVersion", true)]
    [InlineData("User", "LastLoginAt", true)]
    [InlineData("Employee", "FailedLoginAttempts", false)]
    [InlineData("Employee", "FirstName", false)]
    public void Noise_fields_are_left_out(string record, string field, bool noise) => AuditRules.IsNoise(record, field).Should().Be(noise);

    [Fact]
    public void Logs_and_platform_records_are_skipped()
    {
        AuditRules.SkippedRecords.Should().Contain(new[] { "AuditLog", "LoginAuditLog", "RefreshToken", "Notification", "FieldGpsPing", "Tenant", "OutboundSms" });
        AuditRules.SkippedRecords.Should().NotContain("Employee");
    }

    [Fact]
    public void Values_are_written_without_culture()
    {
        AuditRules.Format(new DateOnly(2026, 4, 1)).Should().Be("2026-04-01");
        AuditRules.Format(1234.5m).Should().Be("1234.5");
        AuditRules.Format(true).Should().Be("true");
        AuditRules.Format(Sample.FirstValue).Should().Be("FirstValue");
        AuditRules.Format(new DateTimeOffset(2026, 4, 1, 3, 30, 0, TimeSpan.Zero)).Should().StartWith("2026-04-01T03:30:00");
        AuditRules.Format(null).Should().BeNull();
    }

    [Fact]
    public void Long_values_are_cut() =>
        AuditRules.Format(new string('x', AuditLimits.MaxValueLength + 50))!.Length.Should().Be(AuditLimits.MaxValueLength + 1);

    [Fact]
    public void Changes_pair_old_and_new_values()
    {
        var old = AuditRules.Serialize(new Dictionary<string, string?> { ["FirstName"] = "Asha", ["City"] = null });
        var now = AuditRules.Serialize(new Dictionary<string, string?> { ["FirstName"] = "Asha R", ["City"] = "Pune" });

        AuditRules.Changes(old, now).Should().BeEquivalentTo(new[]
        {
            new AuditChange("FirstName", "Asha", "Asha R"),
            new AuditChange("City", null, "Pune"),
        }, o => o.WithStrictOrdering());
    }

    [Fact]
    public void Changes_of_a_new_record_have_no_old_values() =>
        AuditRules.Changes(null, "{\"Name\":\"Pune\"}").Should().ContainSingle().Which.Should().Be(new AuditChange("Name", null, "Pune"));

    [Fact]
    public void Changes_read_support_entries_and_plain_text()
    {
        AuditRules.Changes(null, "{\"Method\":\"GET\",\"WriteAllowed\":false}").Should().BeEquivalentTo(new[]
        {
            new AuditChange("Method", null, "GET"), new AuditChange("WriteAllowed", null, "false"),
        });
        AuditRules.Changes(null, "not json").Should().ContainSingle().Which.New.Should().Be("not json");
        AuditRules.Changes(null, null).Should().BeEmpty();
        AuditRules.Serialize(new Dictionary<string, string?>()).Should().BeNull();
    }
}
