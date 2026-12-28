using FluentAssertions;
using Workora.Application.Features.Tasks.Commands;
using Workora.Application.Features.Tasks.Common;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Application.Features.Tasks.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Application.UnitTests.Features.Tasks;

public class TaskTests
{
    private static readonly Guid Boss = Guid.NewGuid();
    private static readonly Guid Worker = Guid.NewGuid();
    private static readonly DateOnly Due = new(2026, 12, 10);

    // Manager (employee 1, user Boss) gives employee 2 (user Worker) a task.
    private static TaskItem Given()
    {
        var t = TaskItem.Create(1, " Write report ", null, 2, 1, "Mona K", TaskPriority.High, Due);
        t.CreatedBy = Boss;
        return t;
    }

    private static TaskActor Manager => new(1, Boss, 10, "Mona K", false, true);
    private static TaskActor Assignee => new(2, Worker, 20, "Asha K", false, false);
    private static TaskActor Hr => new(3, Guid.NewGuid(), 30, "Hana K", true, true);
    private static TaskActor Stranger => new(4, Guid.NewGuid(), 40, "Ravi K", false, false);

    [Fact]
    public void Title_is_trimmed_and_status_starts_at_to_do()
    {
        var t = Given();
        t.Title.Should().Be("Write report");
        t.Status.Should().Be(TaskItemStatus.ToDo);
        t.IsSelfTask.Should().BeFalse();
        t.IsOverdue(new DateOnly(2026, 12, 11)).Should().BeTrue();
        t.IsOverdue(Due).Should().BeFalse();
    }

    [Fact]
    public void Assignee_works_and_hands_in_creator_reviews()
    {
        var t = Given();
        Assignee.Actions(t).Should().Match<TaskActionsDto>(a => a.Start && a.Submit && !a.Complete && !a.Cancel && !a.Edit);
        Manager.Actions(t).Should().Match<TaskActionsDto>(a => !a.Start && !a.Complete && a.Cancel && a.Edit);
        Stranger.CanSee(t).Should().BeFalse();
        Hr.CanSee(t).Should().BeTrue();

        t.Start();
        t.Submit();
        t.Status.Should().Be(TaskItemStatus.InReview);
        Assignee.Actions(t).Complete.Should().BeFalse("nobody approves their own work");
        Manager.Actions(t).Should().Match<TaskActionsDto>(a => a.Complete && a.SendBack);
        Hr.Actions(t).Complete.Should().BeTrue();

        t.SendBack();
        t.Status.Should().Be(TaskItemStatus.InProgress);
        t.Submit();
        t.Complete(DateTimeOffset.UtcNow);
        t.CompletedAt.Should().NotBeNull();
        Manager.Actions(t).Reopen.Should().BeTrue();
        t.Reopen();
        t.Status.Should().Be(TaskItemStatus.InProgress);
        t.CompletedAt.Should().BeNull();
    }

    [Fact]
    public void Self_task_has_no_review_step()
    {
        var t = TaskItem.Create(1, "Book travel", null, 2, 2, "Asha K", TaskPriority.Low, Due);
        t.CreatedBy = Worker;
        t.IsSelfTask.Should().BeTrue();
        Assignee.Actions(t).Should().Match<TaskActionsDto>(a => a.Complete && !a.Submit && a.Cancel && a.Edit);
    }

    [Fact]
    public void Closed_tasks_cannot_move_except_reopen_done()
    {
        var t = Given();
        t.Cancel();
        t.Invoking(x => x.Start()).Should().Throw<DomainException>();
        t.Invoking(x => x.Reassign(5)).Should().Throw<DomainException>();
        t.Invoking(x => x.Reopen()).Should().Throw<DomainException>();
        Manager.Actions(t).Should().Match<TaskActionsDto>(a => !a.Cancel && !a.Edit && !a.Reopen && a.Comment);
    }

    [Fact]
    public void Reassigning_starts_again_from_to_do()
    {
        var t = Given();
        t.Start();
        t.Reassign(5);
        t.AssignedToEmployeeId.Should().Be(5);
        t.Status.Should().Be(TaskItemStatus.ToDo);
    }

    [Fact]
    public void Who_may_be_given_a_task()
    {
        var report = Employee(2, managerId: 1);
        var other = Employee(5, managerId: 9);
        Manager.MayAssignTo(report).Should().BeTrue();
        Manager.MayAssignTo(other).Should().BeFalse();
        Assignee.MayAssignTo(Employee(2, managerId: 1)).Should().BeTrue("anyone may give themselves a task");
        Assignee.MayAssignTo(other).Should().BeFalse();
        Hr.MayAssignTo(other).Should().BeTrue();
    }

    [Fact]
    public void Sending_back_needs_a_reason()
    {
        var v = new MoveTaskCommandValidator();
        v.Validate(new MoveTaskCommand(FakeEntityIdResolver.Uuid(1), TaskMove.SendBack, " ")).IsValid.Should().BeFalse();
        v.Validate(new MoveTaskCommand(FakeEntityIdResolver.Uuid(1), TaskMove.SendBack, "Add the totals")).IsValid.Should().BeTrue();
        v.Validate(new MoveTaskCommand(FakeEntityIdResolver.Uuid(1), TaskMove.Start, null)).IsValid.Should().BeTrue();
    }

    private static Employee Employee(int id, int? managerId)
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "ManagerId", managerId);
        return e;
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
        throw new InvalidOperationException(name);
    }
}
