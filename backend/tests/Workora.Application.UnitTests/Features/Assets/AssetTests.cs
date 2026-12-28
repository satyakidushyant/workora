using FluentAssertions;
using Workora.Application.Features.Assets.Commands;
using Workora.Application.Features.Assets.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Application.UnitTests.Features.Assets;

public class AssetTests
{
    private static Asset Laptop() =>
        Asset.Create(1, " MacBook Pro ", " lap-001 ", " Laptop ", " ", 150000m, new DateOnly(2026, 1, 10), null);

    [Fact]
    public void Details_are_trimmed_and_the_tag_is_upper_case()
    {
        var a = Laptop();
        a.Name.Should().Be("MacBook Pro");
        a.AssetTag.Should().Be("LAP-001");
        a.Category.Should().Be("Laptop");
        a.SerialNumber.Should().BeNull();
        a.Status.Should().Be(AssetStatus.Available);
    }

    [Fact]
    public void Assign_and_take_back_keeps_the_history()
    {
        var a = Laptop();
        a.AssignTo(5, new DateOnly(2026, 2, 1), "With charger", 9);
        a.Status.Should().Be(AssetStatus.Assigned);
        a.CurrentAssignment!.EmployeeId.Should().Be(5);
        a.Invoking(x => x.AssignTo(6, new DateOnly(2026, 2, 2), null, 9)).Should().Throw<DomainException>();
        a.Invoking(x => x.Retire(new DateOnly(2026, 2, 5), 9)).Should().Throw<DomainException>();
        a.Invoking(x => x.SendToRepair(new DateOnly(2026, 2, 5), "Fan noise", null, 9)).Should().Throw<DomainException>();

        a.TakeBack(new DateOnly(2026, 3, 1), "Fine", false, 9);
        a.Status.Should().Be(AssetStatus.Available);
        a.CurrentAssignment.Should().BeNull();
        a.LastReturnedDate.Should().Be(new DateOnly(2026, 3, 1));

        a.AssignTo(6, new DateOnly(2026, 3, 2), null, 9);
        a.TakeBack(new DateOnly(2026, 4, 1), "Cracked screen", true, 9);
        a.Status.Should().Be(AssetStatus.InRepair);
        a.Assignments.Should().HaveCount(2);
        a.Assignments.Last().ReturnCondition.Should().Be("Cracked screen");
    }

    [Fact]
    public void Repair_and_retire_follow_the_status()
    {
        var a = Laptop();
        a.Invoking(x => x.BackFromRepair(new DateOnly(2026, 5, 1), null, null, null, 9)).Should().Throw<DomainException>();
        a.SendToRepair(new DateOnly(2026, 5, 1), "Fan noise", null, 9);
        a.Status.Should().Be(AssetStatus.InRepair);
        a.BackFromRepair(new DateOnly(2026, 5, 3), null, null, null, 9);
        a.Status.Should().Be(AssetStatus.Available);
        a.Retire(new DateOnly(2026, 5, 4), 9);
        a.Status.Should().Be(AssetStatus.Retired);
        a.Invoking(x => x.Retire(new DateOnly(2026, 5, 4), 9)).Should().Throw<DomainException>();
        a.Invoking(x => x.AssignTo(5, new DateOnly(2026, 5, 1), null, 9)).Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("LAP-001", true)]
    [InlineData("IT/2026/7", true)]
    [InlineData("-bad", false)]
    [InlineData("has space", false)]
    public void Tags_allow_letters_digits_and_separators(string tag, bool valid)
    {
        var result = new CreateAssetCommandValidator().Validate(new CreateAssetCommand { Name = "X", AssetTag = tag, Category = "Laptop" });
        result.IsValid.Should().Be(valid);
    }

    [Fact]
    public void Returning_for_repair_needs_a_note()
    {
        var v = new ReturnAssetCommandValidator();
        v.Validate(new ReturnAssetCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 3, 1), null, true)).IsValid.Should().BeFalse();
        v.Validate(new ReturnAssetCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 3, 1), null, false)).IsValid.Should().BeTrue();
    }
}
