using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payheads.Commands;
using Workora.Application.Features.Payheads.Common;
using Workora.Application.Features.Payheads.Handlers;
using Workora.Application.Features.Payheads.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Xunit;
using static Workora.Application.UnitTests.Features.Payheads.PayheadRulesTests;

namespace Workora.Application.UnitTests.Features.Payheads;

public class PayheadHandlersTests
{
    private const int Company = 3;
    private readonly Mock<IPayheadRepository> _payheads = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly List<Payhead> _stored = new();
    private readonly Dictionary<string, int> _usage = new();

    public PayheadHandlersTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _user.Setup(u => u.HasPermission(PolicyNames.Payroll.Manage)).Returns(true);
        _payheads.Setup(p => p.GetForCompanyAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync(() => _stored.ToList());
        _payheads.Setup(p => p.GetStructureUsageAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync(() => new Dictionary<string, int>(_usage));
        _payheads.Setup(p => p.AddAsync(It.IsAny<Payhead>(), It.IsAny<CancellationToken>()))
            .Callback<Payhead, CancellationToken>((p, _) => _stored.Add(p)).ReturnsAsync((Payhead p, CancellationToken _) => p);
        _payheads.Setup(p => p.Remove(It.IsAny<Payhead>())).Callback<Payhead>(p => _stored.Remove(p));
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
    }

    private PayheadHandlers Handler() => new(_payheads.Object, _unitOfWork.Object, _tenant.Object, _user.Object);

    private static CreatePayheadCommand Create(string code, string name, ComponentType type = ComponentType.Earning) =>
        new(code, name, type, PayheadCategory.Fixed, CalculationType.Fixed, 500m);

    [Fact]
    public async Task A_payhead_is_added_to_the_active_company_with_its_code_in_capitals()
    {
        var result = await Handler().Handle(Create(" wfh ", " Work from home allowance "), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Code.Should().Be("WFH");
        result.Data.Name.Should().Be("Work from home allowance");
        result.Data.CanDelete.Should().BeTrue();
        _stored.Single().CompanyId.Should().Be(Company);
    }

    [Fact]
    public async Task Without_a_company_nothing_is_read()
    {
        _tenant.Setup(t => t.CompanyId).Returns((int?)null);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(Array.Empty<int>());

        var result = await Handler().Handle(new GetPayheadsQuery(), default);

        result.IsSuccess.Should().BeFalse();
        _payheads.Verify(p => p.GetForCompanyAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_used_code_cannot_change_and_a_used_payhead_cannot_be_removed()
    {
        _stored.Add(Head(1, "HRA", "House rent allowance"));
        _usage["HRA"] = 2;

        var rename = await Handler().Handle(new UpdatePayheadCommand(_stored[0].Uuid, "HRA_NEW", "House rent allowance", ComponentType.Earning,
            PayheadCategory.Fixed, CalculationType.PercentageOfBasic, 50m), default);
        rename.Errors!.Single().Field.Should().Be("code");

        var value = await Handler().Handle(new UpdatePayheadCommand(_stored[0].Uuid, "hra", "House rent", ComponentType.Earning,
            PayheadCategory.Fixed, CalculationType.PercentageOfBasic, 50m), default);
        value.IsSuccess.Should().BeTrue();
        value.Data!.DefaultValue.Should().Be(50m);
        value.Data.UsedIn.Should().Be(2);
        value.Data.CanChangeCode.Should().BeFalse();

        var remove = await Handler().Handle(new DeletePayheadCommand(_stored[0].Uuid), default);
        remove.Message.Should().Be(string.Format(PayheadMessages.InUseFormat, "House rent", 2));
        _stored.Should().ContainSingle();

        var stop = await Handler().Handle(new SetPayheadActiveCommand(_stored[0].Uuid, false), default);
        stop.Data!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task An_unused_payhead_is_removed_and_another_companys_is_not_found()
    {
        _stored.Add(Head(1, "WFH", "Work from home"));

        (await Handler().Handle(new DeletePayheadCommand(Guid.NewGuid()), default)).Message.Should().Be(PayheadMessages.NotFound);
        (await Handler().Handle(new DeletePayheadCommand(_stored[0].Uuid), default)).Data.Should().BeTrue();
        _stored.Should().BeEmpty();
    }

    [Fact]
    public async Task The_usual_payheads_are_added_once_skipping_taken_codes_and_names()
    {
        _stored.Add(Head(1, "HRA", "House rent allowance"));
        _stored.Add(Head(2, "PROVIDENT", "Provident fund", ComponentType.Deduction));

        var first = await Handler().Handle(new AddDefaultPayheadsCommand(), default);
        first.Message.Should().Be(string.Format(PayheadMessages.DefaultsAddedFormat, PayheadDefaults.All.Count - 2));
        _stored.Select(p => p.Code).Should().NotContain("PF");
        first.Data!.MissingDefaults.Should().Be(1);

        var again = await Handler().Handle(new AddDefaultPayheadsCommand(), default);
        again.Message.Should().Be(PayheadMessages.DefaultsAlreadyThere);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Without_manage_permission_nothing_can_be_changed_from_the_list()
    {
        _stored.Add(Head(1, "WFH", "Work from home"));
        _user.Setup(u => u.HasPermission(PolicyNames.Payroll.Manage)).Returns(false);

        var list = await Handler().Handle(new GetPayheadsQuery(), default);

        list.Data!.CanManage.Should().BeFalse();
        list.Data.Items.Single().CanDelete.Should().BeFalse();
    }
}
