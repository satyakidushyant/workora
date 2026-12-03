using FluentAssertions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Common.Tenancy;

public class CompanyAccessResolverTests
{
    private static readonly TenantCompanyInfo India = new(10, Guid.NewGuid(), "IND", "Acme India", true);
    private static readonly TenantCompanyInfo Us = new(11, Guid.NewGuid(), "US", "Acme US", true);
    private static readonly TenantCompanyInfo Closed = new(12, Guid.NewGuid(), "OLD", "Acme Old", false);
    private static readonly TenantInfo Tenant = new(7, Guid.NewGuid(), "ACME", "Acme", TenantStatus.Active, new[] { India, Us, Closed });

    [Fact]
    public void TenantAdmin_GetsEveryActiveCompany()
    {
        var access = new UserAccessInfo(1, 7, null, new[] { new CompanyGrant(11, true) });

        var result = CompanyAccessResolver.Resolve(Tenant, access, isTenantAdmin: true);

        result.Allowed.Select(c => c.Id).Should().BeEquivalentTo(new[] { 10, 11 });
        result.Default!.Id.Should().Be(11);
    }

    [Fact]
    public void Grants_LimitCompanies_AndInactiveCompaniesAreDropped()
    {
        var access = new UserAccessInfo(1, 7, 10, new[] { new CompanyGrant(11, false), new CompanyGrant(12, true) });

        var result = CompanyAccessResolver.Resolve(Tenant, access, isTenantAdmin: false);

        result.Allowed.Select(c => c.Id).Should().Equal(11);
        result.Default!.Id.Should().Be(11);
    }

    [Fact]
    public void NoGrants_FallsBackToEmployeeCompanyOnly()
    {
        var access = new UserAccessInfo(1, 7, 11, Array.Empty<CompanyGrant>());

        var result = CompanyAccessResolver.Resolve(Tenant, access, isTenantAdmin: false);

        result.Allowed.Select(c => c.Id).Should().Equal(11);
        result.Find(India.Uuid).Should().BeNull();
    }

    [Fact]
    public void NoGrantsAndNoEmployee_AllowsNothing()
    {
        var access = new UserAccessInfo(1, 7, null, Array.Empty<CompanyGrant>());

        var result = CompanyAccessResolver.Resolve(Tenant, access, isTenantAdmin: false);

        result.Allowed.Should().BeEmpty();
        result.Default.Should().BeNull();
    }
}
