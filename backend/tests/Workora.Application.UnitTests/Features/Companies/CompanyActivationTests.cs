using AutoMapper;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Commands;
using Workora.Application.Features.Companies.DTOs;
using Workora.Application.Features.Companies.Handlers;
using Workora.Application.Features.Companies.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Companies;

/// <summary>
/// A company is deactivated only when nobody still works there, it is not the last active one and the caller is not
/// working in it (FR-06.6); the owner lists every company, deactivated ones included (FR-06.4).
/// </summary>
public class CompanyActivationTests
{
    private const int TenantId = 7;
    private readonly Mock<ICompanyRepository> _companies = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<ICurrentUserService> _me = new();
    private readonly Mock<IMapper> _mapper = new();
    private readonly List<Company> _all = new();

    public CompanyActivationTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.TenantId).Returns(TenantId);
        _tenant.Setup(t => t.CompanyId).Returns(1);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { 1 });
        _companies.Setup(r => r.GetAllCompaniesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _all);
        _mapper.Setup(m => m.Map<CompanyDto>(It.IsAny<Company>())).Returns(new CompanyDto(Guid.Empty, "", "", null, null, null, null, null, false,
            4, "INR", null, null, null, null, null, null, null, true, DateTimeOffset.UtcNow));
        _mapper.Setup(m => m.Map<IReadOnlyList<CompanyDto>>(It.IsAny<object>())).Returns<object>(o =>
            ((IEnumerable<Company>)o).Select(c => new CompanyDto(c.Uuid, c.Name, c.Code, null, null, null, null, null, false, 4, "INR", null,
                null, null, null, null, null, null, c.IsActive, DateTimeOffset.UtcNow)).ToList());
    }

    private Company Add(int id, string name, bool active = true, int staff = 0, int tenantId = TenantId)
    {
        var c = Company.Create(name, name[..3]);
        c.AssignTenant(tenantId);
        typeof(Company).GetProperty("Id")!.SetValue(c, id);
        if (!active) c.Deactivate();
        _all.Add(c);
        _companies.Setup(r => r.GetByUuidAsync(c.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(c);
        _companies.Setup(r => r.CountCurrentEmployeesAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(staff);
        return c;
    }

    private Task<Workora.Shared.Responses.ApiResponse<CompanyDto>> Set(Company c, bool active) =>
        new SetCompanyActiveCommandHandler(_companies.Object, _tenant.Object, new Mock<ITenantSnapshotProvider>().Object,
            new Mock<IUnitOfWork>().Object, _mapper.Object).Handle(new SetCompanyActiveCommand(c.Uuid, active), CancellationToken.None);

    [Fact]
    public async Task An_empty_company_is_deactivated_and_reactivated()
    {
        Add(1, "Head Co");
        var spare = Add(2, "Spare Co");
        (await Set(spare, false)).IsSuccess.Should().BeTrue();
        spare.IsActive.Should().BeFalse();
        (await Set(spare, true)).IsSuccess.Should().BeTrue();
        spare.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task A_company_with_current_employees_stays_active()
    {
        Add(1, "Head Co");
        var busy = Add(2, "Busy Co", staff: 3);
        var r = await Set(busy, false);
        r.IsSuccess.Should().BeFalse();
        r.Message.Should().Be(string.Format(CompanyMessages.HasCurrentEmployeesFormat, "Busy Co", 3));
        busy.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task The_last_active_company_and_the_one_you_work_in_stay_active()
    {
        var head = Add(1, "Head Co");
        var other = Add(2, "Other Co");
        Add(3, "Old Co", active: false);
        (await Set(head, false)).Message.Should().Be(CompanyMessages.SwitchAwayFirst);
        _tenant.Setup(t => t.CompanyId).Returns(99);
        _all.Remove(head);
        (await Set(other, false)).Message.Should().Be(CompanyMessages.LastActiveCompany);
        other.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Another_organizations_company_is_not_found()
    {
        Add(1, "Head Co");
        var foreign = Add(2, "Foreign Co", tenantId: 8);
        (await Set(foreign, false)).Message.Should().Be(CompanyMessages.NotFound);
        foreign.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task The_owner_lists_every_company_and_others_their_allowed_active_ones()
    {
        Add(1, "Head Co");
        Add(2, "Spare Co");
        Add(3, "Old Co", active: false);
        var handler = new GetCompaniesListQueryHandler(_companies.Object, _tenant.Object, _me.Object, _mapper.Object);

        _me.Setup(m => m.IsInRole(It.IsAny<string>())).Returns<string>(r => r == RoleNames.TenantAdmin);
        (await handler.Handle(new GetCompaniesListQuery(), CancellationToken.None)).Data!.Select(c => c.Id).Should().BeEquivalentTo(_all.Select(c => c.Uuid));

        _me.Setup(m => m.IsInRole(It.IsAny<string>())).Returns<string>(r => r == RoleNames.HRAdmin);
        (await handler.Handle(new GetCompaniesListQuery(), CancellationToken.None)).Data!.Select(c => c.Id).Should().BeEquivalentTo(new[] { _all[0].Uuid });
    }
}
