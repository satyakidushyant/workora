using FluentAssertions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Infrastructure.Caching;
using Workora.Infrastructure.Services;
using Workora.Infrastructure.Storage;

namespace Workora.Application.UnitTests.Common.Tenancy;

public class TenantHardeningTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly Guid CompanyA = Guid.Parse("cccccccc-0000-0000-0000-000000000003");

    private static TenantContext Tenant(Guid tenantUuid, int tenantId, Guid? companyUuid = null, bool support = false, bool sensitive = false)
    {
        var context = new TenantContext();
        context.SetTenant(new TenantContextSnapshot(tenantId, tenantUuid, TenantStatus.Active, companyUuid is null ? null : 10, companyUuid,
            new[] { 10, 11 }, IsPlatformUser: support, IsSupportMode: support, IsSupportSensitiveAllowed: sensitive));
        return context;
    }

    [Fact]
    public async Task Tenant_cache_keys_do_not_leak_between_tenants() // AC-MT-13
    {
        var store = new MemoryCacheService(new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));
        var cacheA = new TenantAwareCacheService(store, Tenant(TenantA, 1));
        var cacheB = new TenantAwareCacheService(store, Tenant(TenantB, 2));

        await cacheA.SetAsync("dashboard:summary", "A data");

        (await cacheA.GetAsync<string>("dashboard:summary")).Should().Be("A data");
        (await cacheB.GetAsync<string>("dashboard:summary")).Should().BeNull();
        cacheA.Scope("dashboard:summary").Should().Be($"t:{TenantA:N}:dashboard:summary");
    }

    [Fact]
    public async Task Platform_keys_are_shared_and_tenant_keys_need_a_tenant()
    {
        var store = new MemoryCacheService(new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));
        var platform = new TenantContext();
        platform.SetPlatform();
        var platformCache = new TenantAwareCacheService(store, platform);

        await platformCache.SetAsync("p:tenant:x", 5);
        (await new TenantAwareCacheService(store, Tenant(TenantA, 1)).GetAsync<int>("p:tenant:x")).Should().Be(5);

        var act = () => platformCache.GetAsync<string>("dashboard:summary");
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public void Storage_folders_are_per_tenant_and_company()
    {
        var now = new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero);

        StorageFolders.For("workora", Tenant(TenantA, 1, CompanyA), "Documents", now)
            .Should().Be($"workora/tenants/{TenantA:N}/companies/{CompanyA:N}/documents/2026/12");
        StorageFolders.For(null, Tenant(TenantA, 1), "../x y", now)
            .Should().Be($"tenants/{TenantA:N}/companies/shared/---x-y/2026/12");

        var platform = new TenantContext();
        platform.SetPlatform();
        StorageFolders.For("workora", platform, "logos", now).Should().Be("workora/platform/logos/2026/12");
    }

    [Fact]
    public void Resolve_company_honours_only_allowed_companies()
    {
        var tenant = Tenant(TenantA, 1, CompanyA);
        tenant.ResolveCompanyId(11).Should().Be(11);
        tenant.ResolveCompanyId(99).Should().Be(10, "a foreign company falls back to the active company");
        tenant.ResolveCompanyId().Should().Be(10);

        new TenantContext().ResolveCompanyId(5).Should().Be(-1, "no tenant matches nothing");

        var platform = new TenantContext();
        platform.SetPlatform();
        platform.ResolveCompanyId(5).Should().Be(5);
        platform.ResolveCompanyId().Should().BeNull();
    }

    [Fact]
    public void Sensitive_data_is_masked_only_in_support_mode_without_permission()
    {
        Tenant(TenantA, 1).CanViewSensitiveData.Should().BeTrue();
        Tenant(TenantA, 1, support: true).CanViewSensitiveData.Should().BeFalse();
        Tenant(TenantA, 1, support: true, sensitive: true).CanViewSensitiveData.Should().BeTrue();
    }

    [Fact]
    public void Masker_masks_nested_marked_properties()
    {
        var response = new Holder
        {
            Items = { new Item { Account = "123456789012", Link = "https://files/x.pdf", Plain = "keep" } },
            Single = new Item { Account = "12", Link = null, Plain = "keep" }
        };

        SensitiveDataMasker.Mask(response);

        response.Items[0].Account.Should().Be("********9012");
        response.Items[0].Link.Should().BeEmpty();
        response.Items[0].Plain.Should().Be("keep");
        response.Single!.Account.Should().Be("**");
        response.Single.Plain.Should().Be("keep");
    }

    [Fact]
    public void Cancelled_tenant_is_due_for_purge_after_ninety_days()
    {
        var tenant = Workora.Domain.Entities.Tenant.Create("ACME", "Acme", "admin@acme.test");
        tenant.PurgeDueAt.Should().BeNull();

        var cancelled = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        tenant.Cancel(cancelled);
        tenant.PurgeDueAt.Should().Be(cancelled.AddDays(Workora.Domain.Entities.Tenant.PurgeAfterDays));

        tenant.MarkPurged(cancelled.AddDays(91));
        tenant.PurgeDueAt.Should().BeNull();
        tenant.PrimaryEmail.Should().NotContain("acme.test");
        var reactivate = () => tenant.Activate();
        reactivate.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Only_cancelled_tenants_can_be_purged()
    {
        var tenant = Workora.Domain.Entities.Tenant.Create("ACME", "Acme", "admin@acme.test");
        var act = () => tenant.MarkPurged(DateTimeOffset.UtcNow);
        act.Should().Throw<InvalidOperationException>();
    }

    private sealed class Holder
    {
        public List<Item> Items { get; } = new();

        public Item? Single { get; set; }
    }

    private sealed class Item
    {
        [SensitiveData]
        public string Account { get; set; } = string.Empty;

        [SensitiveData(SensitiveMask.Hidden)]
        public string? Link { get; set; }

        public string Plain { get; set; } = string.Empty;
    }
}
