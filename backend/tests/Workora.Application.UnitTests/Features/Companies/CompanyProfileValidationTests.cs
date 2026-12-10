using FluentAssertions;
using Workora.Application.Features.Companies.Commands;
using Workora.Application.Features.Companies.Validators;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Companies;

/// <summary>
/// The company profile's Indian statutory registrations (FR-06.1): formats, the PAN inside the GSTIN and the GSTIN's state.
/// </summary>
public class CompanyProfileValidationTests
{
    private static UpdateCompanyProfileCommand Profile(string currency = "INR", string? cin = "U72200MH2020PTC123456", string? pan = "ABCDE1234F",
        string? tan = "MUMA12345B", string? gstin = "27ABCDE1234F1Z5", string? pf = "MH/BAN/0012345/000", string? esic = "12345678901234567",
        string? pt = "27123456789P", string? state = "MH") =>
        new(null, "Acme India Pvt Ltd", cin, pan, null, null, null, 4, currency, null, tan, gstin, pf, esic, pt, state);

    private static IEnumerable<string> Errors(UpdateCompanyProfileCommand c) =>
        new UpdateCompanyProfileCommandValidator().Validate(c).Errors.Select(e => e.ErrorMessage);

    [Fact]
    public void A_complete_indian_profile_and_an_empty_one_are_valid()
    {
        Errors(Profile()).Should().BeEmpty();
        Errors(Profile(cin: null, pan: null, tan: null, gstin: null, pf: null, esic: null, pt: null, state: null)).Should().BeEmpty();
    }

    [Fact]
    public void Lower_case_and_spaces_are_accepted()
    {
        Errors(Profile(pan: "abcde 1234f", gstin: "27abcde1234f1z5", tan: " muma12345b ")).Should().BeEmpty();
    }

    [Fact]
    public void Each_malformed_registration_is_refused()
    {
        Errors(Profile(cin: "X1", pan: "ABC", tan: "123", gstin: "NOPE", pf: "12", esic: "99", pt: "#!")).Should().BeEquivalentTo(
            CompanyMessages.CinFormat, CompanyMessages.PanFormat, CompanyMessages.TanFormat, CompanyMessages.GstinFormat,
            CompanyMessages.PfCodeFormat, CompanyMessages.EsicCodeFormat, CompanyMessages.PtNumberFormat);
    }

    [Fact]
    public void The_gstin_must_carry_the_pan_and_the_state_code()
    {
        Errors(Profile(gstin: "27ZZZZZ9999Z1Z5")).Should().ContainSingle().Which.Should().Be(CompanyMessages.GstinPanMismatch);
        Errors(Profile(state: "KA")).Should().ContainSingle().Which.Should().Contain("Karnataka").And.Contain("29");
    }

    [Fact]
    public void An_unknown_state_is_refused()
    {
        Errors(Profile(state: "ZZ", gstin: null)).Should().ContainSingle().Which.Should().Be(CompanyMessages.UnknownState);
    }

    [Fact]
    public void Cin_and_pan_formats_apply_only_to_a_rupee_company()
    {
        Errors(Profile(currency: "USD", cin: "DE-HRB-1234", pan: "US-99-1234567", gstin: null)).Should().BeEmpty();
    }

    [Fact]
    public void Normalized_stores_upper_case_without_spaces_or_slashes()
    {
        var n = Profile(pan: " abcde 1234f ", pf: "mh/ban/0012345/000", state: "mh").Normalized();
        n.TaxId.Should().Be("ABCDE1234F");
        n.PfEstablishmentCode.Should().Be("MHBAN0012345000");
        n.StateCode.Should().Be("MH");
        Profile(tan: "  ").Normalized().Tan.Should().BeNull();
    }
}
