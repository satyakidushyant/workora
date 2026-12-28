using FluentAssertions;
using Xunit;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Payroll;

public class PayrollApprovalChainTests
{
    private const int Hr = 10, Finance = 20, Leadership = 30;

    private static readonly PayrollApprovalLevel[] Levels =
    {
        PayrollApprovalLevel.Create(1, 1, "HR", Hr),
        PayrollApprovalLevel.Create(1, 2, "Finance", Finance),
        PayrollApprovalLevel.Create(1, 3, "Leadership", Leadership),
    };

    private static PayrollRunApprovalRow Signed(int level, int role, int user, int round = 1) =>
        new(round, PayrollApprovalAction.Approved, level, "x", role, user, $"User {user}", DateTimeOffset.UnixEpoch.AddHours(level), null);

    [Fact]
    public void Levels_are_signed_in_order_by_holders_of_their_role()
    {
        var none = PayrollApprovalChain.Signatures(Levels, Array.Empty<PayrollRunApprovalRow>(), 1);
        var turn = PayrollApprovalChain.TurnOf(Levels, none, 7, new[] { Finance });
        turn.Level!.Name.Should().Be("HR");
        turn.CanSign.Should().BeFalse("Finance signs only after HR");
        turn.Reason.Should().Contain("HR");

        turn = PayrollApprovalChain.TurnOf(Levels, none, 5, new[] { Hr });
        turn.CanSign.Should().BeTrue();
        turn.IsLast.Should().BeFalse();
    }

    [Fact]
    public void One_person_signs_one_level_and_the_last_signature_approves()
    {
        var two = PayrollApprovalChain.Signatures(Levels, new[] { Signed(1, Hr, 5), Signed(2, Finance, 6) }, 1);
        PayrollApprovalChain.TurnOf(Levels, two, 5, new[] { Hr, Leadership }).Reason.Should().Be(PayrollApprovalMessages.AlreadySigned);
        var last = PayrollApprovalChain.TurnOf(Levels, two, 8, new[] { Leadership });
        last.CanSign.Should().BeTrue();
        last.IsLast.Should().BeTrue();
        last.Level!.Name.Should().Be("Leadership");
    }

    [Fact]
    public void Signatures_of_an_earlier_round_or_of_a_level_given_another_role_do_not_count()
    {
        var history = new[] { Signed(1, Hr, 5, round: 1), Signed(2, Finance, 6, round: 2), Signed(3, Hr, 9, round: 2) };
        var counted = PayrollApprovalChain.Signatures(Levels, history, 2);
        counted.Keys.Should().Equal(2);
        PayrollApprovalChain.Next(Levels, counted)!.Name.Should().Be("HR");
    }

    [Fact]
    public void Without_levels_there_is_no_turn_to_wait_for()
    {
        var turn = PayrollApprovalChain.TurnOf(Array.Empty<PayrollApprovalLevel>(), new Dictionary<int, PayrollRunApprovalRow>(), 1, Array.Empty<int>());
        turn.Level.Should().BeNull();
        turn.CanSign.Should().BeTrue();
    }

    [Fact]
    public void Anyone_holding_a_level_role_may_send_back()
    {
        PayrollApprovalChain.CanSendBack(Levels, new[] { Leadership }).Should().BeTrue();
        PayrollApprovalChain.CanSendBack(Levels, new[] { 99 }).Should().BeFalse();
    }

    [Fact]
    public void A_run_shows_each_level_with_who_signed_and_who_is_waiting()
    {
        var run = PayrollRun.Create(1, 11, 2026);
        run.SetPayslips(Array.Empty<Payslip>());
        var history = new[] { Signed(1, Hr, 5, round: run.ApprovalRound) };
        var names = new Dictionary<int, string> { [Hr] = "HR approver", [Finance] = "Finance Manager", [Leadership] = "Directors" };

        var view = PayrollApprovalView.Build(run, Levels, history, names, 6, new[] { Finance }, mayApprove: true);
        view.Steps.Select(s => s.Status).Should().Equal("Signed", "Waiting", "Later");
        view.Steps[0].SignedBy.Should().Be("User 5");
        view.Steps[1].RoleName.Should().Be("Finance Manager");
        view.Waiting.Should().Be("Finance");
        view.CanApprove.Should().BeTrue();
        view.CanSendBack.Should().BeTrue();

        var other = PayrollApprovalView.Build(run, Levels, history, names, 7, new[] { Leadership }, mayApprove: true);
        other.CanApprove.Should().BeFalse();
        other.CannotApproveReason.Should().Contain("Finance");

        var viewer = PayrollApprovalView.Build(run, Levels, history, names, 7, new[] { Finance }, mayApprove: false);
        viewer.CanApprove.Should().BeFalse();
        viewer.CanSendBack.Should().BeFalse();
    }

    [Fact]
    public void Calculating_again_sending_back_or_cancelling_starts_a_new_round()
    {
        var run = PayrollRun.Create(1, 11, 2026);
        run.SetPayslips(Array.Empty<Payslip>());
        var round = run.ApprovalRound;
        run.SendBack();
        run.ApprovalRound.Should().Be(round + 1);
        run.SetPayslips(Array.Empty<Payslip>());
        run.ApprovalRound.Should().Be(round + 2);
        run.Cancel();
        run.ApprovalRound.Should().Be(round + 3);
    }

    [Fact]
    public void Levels_are_checked()
    {
        var validator = new SavePayrollApprovalLevelsCommandValidator();
        Errors(validator, new PayrollApprovalLevelInput("HR", FakeEntityIdResolver.Uuid(1)), new PayrollApprovalLevelInput(" hr ", FakeEntityIdResolver.Uuid(2))).Should().Contain(PayrollApprovalMessages.NamesRepeated);
        Errors(validator, new PayrollApprovalLevelInput(" ", FakeEntityIdResolver.Uuid(1))).Should().Contain(PayrollApprovalMessages.NameRequired);
        Errors(validator, new PayrollApprovalLevelInput(new string('a', 51), FakeEntityIdResolver.Uuid(1))).Should().Contain(PayrollApprovalMessages.NameTooLong);
        Errors(validator, Enumerable.Range(1, 6).Select(i => new PayrollApprovalLevelInput($"L{i}", FakeEntityIdResolver.Uuid(i))).ToArray()).Should().Contain(PayrollApprovalMessages.TooManyLevels);
        Errors(validator).Should().BeEmpty("an empty chain removes the levels");

        var sendBack = new SendBackPayrollRunCommandValidator();
        sendBack.Validate(new SendBackPayrollRunCommand(FakeEntityIdResolver.Uuid(1), " ")).Errors.Select(e => e.ErrorMessage).Should().Contain(PayrollApprovalMessages.ReasonRequired);
        sendBack.Validate(new SendBackPayrollRunCommand(FakeEntityIdResolver.Uuid(1), new string('a', 501))).Errors.Select(e => e.ErrorMessage).Should().Contain(PayrollApprovalMessages.ReasonTooLong);
    }

    private static IEnumerable<string> Errors(SavePayrollApprovalLevelsCommandValidator validator, params PayrollApprovalLevelInput[] levels) =>
        validator.Validate(new SavePayrollApprovalLevelsCommand(levels)).Errors.Select(e => e.ErrorMessage);
}
