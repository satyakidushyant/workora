using FluentAssertions;
using Moq;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Branches.Validators;
using Workora.Application.Features.Designations.Commands;
using Workora.Application.Features.Designations.Validators;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Common;

/// <summary>Uuids in, ids inside (FR-AC.17, FR-04.10): how a uuid from a request becomes an internal id, or a refusal.</summary>
public class EntityIdResolverTests
{
    private static readonly FakeEntityIdResolver Ids = new();
    private static readonly Guid Unknown = Guid.NewGuid();

    [Fact]
    public async Task A_known_uuid_exists_an_unknown_one_does_not_and_a_missing_optional_one_is_fine()
    {
        (await Ids.ExistsAsync<Branch>(FakeEntityIdResolver.Uuid(4), default)).Should().BeTrue();
        (await Ids.ExistsAsync<Branch>(Unknown, default)).Should().BeFalse();
        (await Ids.ExistsAsync<Branch>((Guid?)null, default)).Should().BeTrue();
        (await Ids.AllExistAsync<Branch>(new[] { FakeEntityIdResolver.Uuid(1), FakeEntityIdResolver.Uuid(2) }, default)).Should().BeTrue();
        (await Ids.AllExistAsync<Branch>(new[] { FakeEntityIdResolver.Uuid(1), Unknown }, default)).Should().BeFalse();
    }

    [Fact]
    public async Task A_filter_on_an_unknown_uuid_matches_nothing_rather_than_everything()
    {
        (await Ids.FilterIdAsync<Department>(null, default)).Should().BeNull("no filter");
        (await Ids.FilterIdAsync<Department>(FakeEntityIdResolver.Uuid(7), default)).Should().Be(7);
        (await Ids.FilterIdAsync<Department>(Unknown, default)).Should().Be(EntityIdResolverExtensions.NoMatch);
    }

    [Fact]
    public async Task Requiring_an_unknown_uuid_is_not_found()
    {
        (await Ids.RequireIdAsync<Company>(FakeEntityIdResolver.Uuid(3), default)).Should().Be(3);
        (await Ids.RequireIdsAsync<Company>(new[] { FakeEntityIdResolver.Uuid(3), FakeEntityIdResolver.Uuid(5) }, default)).Should().Equal(3, 5);

        await FluentActions.Awaiting(() => Ids.RequireIdAsync<Company>(Unknown, default)).Should().ThrowAsync<NotFoundException>();
        await FluentActions.Awaiting(() => Ids.RequireIdsAsync<Company>(new[] { Unknown }, default)).Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task A_company_named_by_an_unknown_uuid_falls_back_like_an_unknown_id_did()
    {
        var tenant = new Mock<ITenantContext>();
        tenant.Setup(t => t.HasTenant).Returns(true);
        tenant.Setup(t => t.CompanyId).Returns(3);
        tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { 3, 4 });

        (await tenant.Object.ResolveCompanyIdAsync(Ids, FakeEntityIdResolver.Uuid(4), default)).Should().Be(4);
        (await tenant.Object.ResolveCompanyIdAsync(Ids, null, default)).Should().Be(3);
        (await tenant.Object.ResolveCompanyIdAsync(Ids, Unknown, default)).Should().Be(3);
        (await tenant.Object.ResolveCompanyIdAsync(Ids, FakeEntityIdResolver.Uuid(9), default)).Should().Be(3, "a company the caller may not open");
    }

    [Fact]
    public async Task An_unknown_uuid_in_a_body_is_a_field_error_with_a_plain_message()
    {
        var branch = await new CreateBranchCommandValidator(Ids)
            .ValidateAsync(new CreateBranchCommand(Unknown, "Pune", "PUN", "Pune", null, "Asia/Kolkata", false));
        branch.Errors.Should().ContainSingle(e => e.PropertyName == "CompanyId" && e.ErrorMessage == ReferenceMessages.CompanyNotFound);

        var empty = await new CreateBranchCommandValidator(Ids)
            .ValidateAsync(new CreateBranchCommand(Guid.Empty, "Pune", "PUN", "Pune", null, "Asia/Kolkata", false));
        empty.Errors.Should().ContainSingle(e => e.PropertyName == "CompanyId", "an empty uuid is not looked up");

        var designation = await new CreateDesignationCommandValidator(Ids).ValidateAsync(new CreateDesignationCommand(Unknown, "Engineer", 1, null, null));
        designation.Errors.Should().ContainSingle(e => e.PropertyName == "DepartmentId" && e.ErrorMessage == ReferenceMessages.DepartmentNotFound);
    }
}
