using FluentAssertions;
using MediatR;
using Moq;
using Workora.Application.Common.Behaviors;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FinancialYears.Commands;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.SalaryRevisions.Commands;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Shared.Constants.Errors;

namespace Workora.Application.UnitTests.Common;

/// <summary>The payroll lock (NFR-SEC.6, NFR-PERF.1).</summary>
public class PayrollRunLockBehaviorTests
{
    private readonly Mock<IPayrollRunLock> _lock = new();
    private readonly Mock<ITenantContext> _tenant = new();

    private async Task<bool> Run<T>(T request) where T : notnull
    {
        var called = false;
        var behavior = new PayrollRunLockBehavior<T, int>(_lock.Object, _tenant.Object, new FakeEntityIdResolver());
        await behavior.Handle(request, _ => { called = true; return Task.FromResult(1); }, CancellationToken.None);
        return called;
    }

    [Fact]
    public async Task Every_command_that_changes_a_run_locks_payroll()
    {
        (await Run(new ProcessPayrollRunCommand(FakeEntityIdResolver.Uuid(11)))).Should().BeTrue();
        await Run(new ApprovePayrollRunCommand(FakeEntityIdResolver.Uuid(12)));
        await Run(new SendBackPayrollRunCommand(FakeEntityIdResolver.Uuid(13), "Fix the bonus"));
        await Run(new CancelPayrollRunCommand(FakeEntityIdResolver.Uuid(14)));
        await Run(new DisbursePayrollRunCommand(FakeEntityIdResolver.Uuid(15)));
        foreach (var id in new[] { 11, 12, 13, 14, 15 })
        {
            _lock.Verify(l => l.AcquireForRunAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Fact]
    public async Task Creating_a_run_locks_that_companys_payroll()
    {
        await Run(new CreatePayrollRunCommand(FakeEntityIdResolver.Uuid(4), 11, 2026));
        _lock.Verify(l => l.AcquireAsync(4, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Commands_that_depend_on_approved_payroll_lock_the_active_company()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(9);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { 9 });
        await Run(new CreateOffCycleRunCommand(12, 2026, "Bonus", Array.Empty<OffCycleLineInput>()));
        await Run(new ApproveSalaryRevisionCommand(FakeEntityIdResolver.Uuid(1), null));
        await Run(new CloseFinancialYearCommand(FakeEntityIdResolver.Uuid(2)));
        _lock.Verify(l => l.AcquireAsync(9, It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task Other_requests_take_no_lock()
    {
        (await Run(new GetPayrollRunByIdQuery(FakeEntityIdResolver.Uuid(3)))).Should().BeTrue();
        _lock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_busy_payroll_stops_the_command_before_it_runs()
    {
        _lock.Setup(l => l.AcquireForRunAsync(7, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException(ErrorCodes.PayrollRunBusy, "busy"));
        var called = false;
        var behavior = new PayrollRunLockBehavior<ProcessPayrollRunCommand, int>(_lock.Object, _tenant.Object, new FakeEntityIdResolver());

        var act = () => behavior.Handle(new ProcessPayrollRunCommand(FakeEntityIdResolver.Uuid(7)), _ => { called = true; return Task.FromResult(1); }, CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.ErrorCode.Should().Be(ErrorCodes.PayrollRunBusy);
        called.Should().BeFalse();
    }

    [Fact]
    public void Lock_keys_differ_by_company_and_cover_every_month()
    {
        PayrollLockKey.For(4).Should().Be((4, -1));
        PayrollLockKey.For(5).Should().NotBe(PayrollLockKey.For(4));
    }
}
