using FluentAssertions;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Branches.Validators;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.Payroll;

public class ProfessionalTaxTests
{
    [Theory]
    [InlineData("MH", Gender.Male, 7500, 6, 0)]
    [InlineData("MH", Gender.Male, 9000, 6, 175)]
    [InlineData("MH", Gender.Male, 20000, 6, 200)]
    [InlineData("MH", Gender.Male, 20000, 2, 300)]
    [InlineData("MH", Gender.Female, 25000, 6, 0)]
    [InlineData("MH", Gender.Female, 30000, 2, 300)]
    [InlineData("MH", Gender.Other, 9000, 6, 175)]
    [InlineData("KA", Gender.Male, 24999, 6, 0)]
    [InlineData("KA", Gender.Female, 25000, 6, 200)]
    [InlineData("KA", Gender.Male, 40000, 2, 300)]
    [InlineData("GJ", Gender.Male, 11999, 6, 0)]
    [InlineData("GJ", Gender.Male, 12000, 2, 200)]
    [InlineData("WB", Gender.Male, 10000, 6, 0)]
    [InlineData("WB", Gender.Male, 12000, 6, 110)]
    [InlineData("WB", Gender.Male, 20000, 6, 130)]
    [InlineData("WB", Gender.Male, 30000, 6, 150)]
    [InlineData("WB", Gender.Male, 50000, 6, 200)]
    [InlineData("TS", Gender.Male, 18000, 6, 150)]
    [InlineData("AP", Gender.Male, 25000, 6, 200)]
    [InlineData("TN", Gender.Male, 3000, 6, 0)]
    [InlineData("TN", Gender.Male, 20000, 6, 208.33)]
    [InlineData("DL", Gender.Male, 90000, 6, 0)]
    [InlineData(null, Gender.Male, 90000, 6, 0)]
    public void Deducts_the_states_slab(string? state, Gender gender, double wages, int month, double expected)
    {
        ProfessionalTax.Monthly(state, gender, (decimal)wages, month).Should().Be((decimal)expected);
    }

    [Fact]
    public void Only_states_with_slabs_are_taxed()
    {
        ProfessionalTax.HasSlabs("mh").Should().BeTrue();
        ProfessionalTax.HasSlabs("DL").Should().BeFalse();
        ProfessionalTax.HasSlabs(null).Should().BeFalse();
        ProfessionalTax.StatesWithSlabs.Should().OnlyContain(s => ProfessionalTax.States.ContainsKey(s));
    }

    [Fact]
    public void A_branch_keeps_its_state_as_an_upper_case_code()
    {
        var branch = Branch.Create(1, "Pune", "PUN", "Pune", state: " mh ");
        branch.State.Should().Be("MH");
        branch.Update("Pune", "PUN", "Pune", null, "Asia/Kolkata", false, "");
        branch.State.Should().BeNull();
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("KA", true)]
    [InlineData("ka", true)]
    [InlineData("XX", false)]
    [InlineData("Maharashtra", false)]
    public async Task The_branch_state_must_be_a_known_code(string? state, bool valid)
    {
        (await new CreateBranchCommandValidator(new FakeEntityIdResolver())
                .ValidateAsync(new CreateBranchCommand(FakeEntityIdResolver.Uuid(1), "Pune", "PUN", "Pune", null, "UTC", false, state)))
            .IsValid.Should().Be(valid);
        new UpdateBranchCommandValidator().Validate(new UpdateBranchCommand(FakeEntityIdResolver.Uuid(1), "Pune", "PUN", "Pune", null, "UTC", false, state))
            .IsValid.Should().Be(valid);
    }
}
