using AutoMapper;
using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.AttendanceDevices.Commands;
using Workora.Application.Features.AttendanceDevices.Common;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Application.Features.AttendanceDevices.Handlers;
using Workora.Application.Features.AttendanceDevices.Queries;
using Workora.Application.Features.Documents.Commands;
using Workora.Application.Features.Documents.Common;
using Workora.Application.Features.Documents.Handlers;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.Handlers;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Application.Features.Helpdesk.Common;
using Workora.Application.Features.Helpdesk.Handlers;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.Handlers;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Performance.Commands;
using Workora.Application.Features.Performance.Common;
using Workora.Application.Features.Performance.Handlers;
using Workora.Application.Features.Shifts.Common;
using Workora.Application.Features.Training.Commands;
using Workora.Application.Features.Training.Common;
using Workora.Application.Features.Training.Handlers;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Common;

/// <summary>
/// The self-service and approval rules compare people by uuid or by the id behind it (FR-AC.17). An unknown uuid must never be read as
/// "myself", "nobody" or "the company".
/// </summary>
public class UuidAccessTests
{
    private const int CompanyId = 1;
    private static readonly FakeEntityIdResolver Ids = new();
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 4);
    private static readonly Guid Unknown = Guid.NewGuid();

    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Employee _asha;
    private readonly Employee _ravi;

    public UuidAccessTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(CompanyId);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { CompanyId });
        _asha = Person(10, "Asha");
        _ravi = Person(11, "Ravi");
    }

    private static Guid U(int id) => FakeEntityIdResolver.Uuid(id);

    private Employee Person(int id, string first, int? managerId = null)
    {
        var e = Employee.Create(CompanyId, $"E{id}", first, "K", EmailAddress.Create($"e{id}@example.test"), null, $"NID{id}", new DateOnly(1990, 5, 1),
            Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 15), 1, 1, 1, managerId, null);
        e.Id = id;
        typeof(Employee).GetProperty(nameof(Employee.Uuid))!.SetValue(e, U(id));
        _employees.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(e);
        _employees.Setup(r => r.GetByUuidAsync(U(id), It.IsAny<CancellationToken>())).ReturnsAsync(e);
        return e;
    }

    [Fact]
    public async Task Ids_that_match_nothing_stay_apart_from_none()
    {
        (await Ids.IdOrNoMatchAsync<Employee>(Unknown, default)).Should().Be(EntityIdResolverExtensions.NoMatch);
        (await Ids.IdsOrNoMatchAsync<Employee>([U(3), U(3), Unknown], default)).Should().BeEquivalentTo(new[] { 3, EntityIdResolverExtensions.NoMatch });
        (await Ids.IdsOrNoMatchAsync<Employee>(null, default)).Should().BeEmpty();
        (await Ids.FindUuidAsync<Employee>(3, default)).Should().Be(U(3));
        (await Ids.FindUuidAsync<Employee>(null, default)).Should().BeNull();
    }

    [Fact]
    public async Task A_reference_the_caller_cannot_see_is_kept_when_null_comes_back()
    {
        var hidden = new Mock<IEntityIdResolver>();
        hidden.Setup(i => i.FindUuidsAsync<Employee>(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, Guid>());

        (await hidden.Object.RequireIdOrKeepHiddenAsync<Employee>(null, 5, default)).Should().Be(5, "the form showed no manager");
        (await Ids.RequireIdOrKeepHiddenAsync<Employee>(null, 5, default)).Should().BeNull("the form showed the manager and they were removed");
        (await Ids.RequireIdOrKeepHiddenAsync<Employee>(U(6), 5, default)).Should().Be(6);
        (await Ids.RequireIdOrKeepHiddenAsync<Employee>(null, null, default)).Should().BeNull();
    }

    [Fact]
    public void Employment_history_comes_newest_first_because_a_uuid_says_nothing_about_order()
    {
        static EmployeeEmploymentHistory Row(int id, DateOnly day)
        {
            var row = (EmployeeEmploymentHistory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(EmployeeEmploymentHistory));
            row.Id = id;
            typeof(EmployeeEmploymentHistory).GetProperty(nameof(EmployeeEmploymentHistory.EffectiveDate))!.SetValue(row, day);
            return row;
        }

        EmploymentHistoryUuids.NewestFirst([Row(1, Today), Row(2, Today.AddDays(-5)), Row(3, Today)]).Select(r => r.Id).Should().Equal(3, 1, 2);
    }

    private ApplyLeaveCommandHandler Leave(bool manages, bool linked = true)
    {
        var userUuid = Guid.NewGuid();
        var user = User.Create(EmailAddress.Create("asha@example.test"), "Asha", "K", "hash");
        user.Id = 40;
        var current = new Mock<ICurrentUserService>();
        current.Setup(c => c.UserId).Returns(userUuid);
        current.Setup(c => c.HasPermission(It.IsAny<string>())).Returns(manages);
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetByUuidAsync(userUuid, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _employees.Setup(r => r.GetByUserIdAsync(40, It.IsAny<CancellationToken>())).ReturnsAsync(linked ? _asha : null);
        return new ApplyLeaveCommandHandler(new Mock<ILeaveRequestRepository>().Object, new Mock<ILeaveBalanceRepository>().Object,
            new Mock<ILeaveYears>().Object, _employees.Object, users.Object, new Mock<IHolidayRepository>().Object, new Mock<IEmployeeDaysOff>().Object,
            current.Object, _unitOfWork.Object, new Mock<INotifier>().Object, new Mock<IMapper>().Object, Ids);
    }

    private static ApplyLeaveCommand Apply(Guid? employeeId) => new(FakeEntityIdResolver.Uuid(1), Today, Today, "Family event", EmployeeId: employeeId);

    [Fact]
    public async Task Leave_for_someone_else_needs_leave_manage()
    {
        (await Leave(manages: false).Handle(Apply(_ravi.Uuid), default)).Message.Should().Be(LeaveMessages.YouCanOnlyApplyForYour);
        (await Leave(manages: false).Handle(Apply(Unknown), default)).Message.Should().Be(LeaveMessages.YouCanOnlyApplyForYour);
        (await Leave(manages: true).Handle(Apply(Unknown), default)).Message.Should().Be(EmployeeMessages.NotFound, "an unknown person is not oneself");
        (await Leave(manages: false, linked: false).Handle(Apply(Guid.Empty), default)).Message.Should().Be(LeaveMessages.YouCanOnlyApplyForYour);

        // Past the check: the leave type is looked up next.
        (await Leave(manages: false).Handle(Apply(_asha.Uuid), default)).Message.Should().Be(LeaveMessages.TypeNotFound);
        (await Leave(manages: false).Handle(Apply(null), default)).Message.Should().Be(LeaveMessages.TypeNotFound);
        (await Leave(manages: true).Handle(Apply(_ravi.Uuid), default)).Message.Should().Be(LeaveMessages.TypeNotFound);
    }

    [Fact]
    public async Task Punches_of_an_unknown_device_are_not_taken_as_punches_without_one()
    {
        var devices = new Mock<IAttendanceDeviceRepository>();
        var punches = new Mock<IPunchProcessor>();
        devices.Setup(d => d.GetPunchesPagedAsync(CompanyId, It.IsAny<int?>(), null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<AttendancePunch>(), 0));
        var handler = new AttendanceDeviceHandlers(devices.Object, new Mock<IGenericRepository<Branch>>().Object, punches.Object, _tenant.Object,
            _unitOfWork.Object, _clock.Object, Ids);

        (await handler.Handle(new UploadPunchesCommand(Unknown, [new DevicePunchDto("E1", Now)]), default)).Message
            .Should().Be(AttendanceDeviceMessages.NotFound);
        punches.VerifyNoOtherCalls();

        await handler.Handle(new GetAttendancePunchesQuery(Unknown), default);
        devices.Verify(d => d.GetPunchesPagedAsync(CompanyId, EntityIdResolverExtensions.NoMatch, null, null, 1, 20, It.IsAny<CancellationToken>()), Times.Once,
            "an unknown device lists nothing, not everything");
        await handler.Handle(new GetAttendancePunchesQuery(), default);
        devices.Verify(d => d.GetPunchesPagedAsync(CompanyId, null, null, null, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_document_for_an_unknown_employee_is_not_kept_as_a_company_document(bool hr)
    {
        var documents = new Mock<IDocumentRepository>();
        var storage = new Mock<IFileStorageService>();
        var actors = new Mock<IDocumentActorResolver>();
        actors.Setup(a => a.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new DocumentActor(10, "Asha K", true, hr));
        var handler = new DocumentCommandHandlers(documents.Object, _employees.Object, actors.Object, storage.Object, _clock.Object, _unitOfWork.Object,
            _tenant.Object, new Mock<INotifier>().Object, Ids);
        var file = new UploadedFile(new MemoryStream(new byte[10]), "pan.pdf", "application/pdf", 10);

        var unknown = await handler.Handle(new UploadDocumentCommand(Unknown, "PAN", DocumentCategory.Pan, null, null, false, file), default);
        unknown.Message.Should().Be(hr ? DocumentMessages.EmployeeNotFound : DocumentMessages.ActionNotAllowed);

        if (!hr)
        {
            var someoneElse = await handler.Handle(new UploadDocumentCommand(_ravi.Uuid, "PAN", DocumentCategory.Pan, null, null, false, file), default);
            someoneElse.Message.Should().Be(DocumentMessages.ActionNotAllowed);
        }

        documents.Verify(d => d.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()), Times.Never);
        storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_ticket_is_not_taken_when_the_assignee_is_unknown()
    {
        var ticket = HelpdeskTicket.Create(CompanyId, "TKT-1", 2, TicketCategory.Payroll, "Payslip", "Missing", TicketPriority.High);
        var tickets = new Mock<IHelpdeskTicketRepository>();
        tickets.Setup(t => t.GetDetailAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(ticket);
        var actors = new Mock<IHelpdeskActorResolver>();
        actors.Setup(a => a.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new HelpdeskActor(10, 40, "Asha K", true));
        var handler = new HelpdeskCommandHandlers(tickets.Object, _employees.Object, actors.Object, _clock.Object, _unitOfWork.Object, _tenant.Object,
            new Mock<INotifier>().Object, Ids);

        (await handler.Handle(new AssignTicketCommand(FakeEntityIdResolver.Uuid(1), Unknown), default)).Errors.Should()
            .ContainSingle(e => e.Field == "assigneeId" && e.Message == HelpdeskMessages.ChooseAgentOfThisCompany);
        (await handler.Handle(new AssignTicketCommand(FakeEntityIdResolver.Uuid(1), U(2)), default)).Message.Should().Be(HelpdeskMessages.CannotAssignToRaiser);
        ticket.AssignedToEmployeeId.Should().BeNull();

        await handler.Handle(new AssignTicketCommand(FakeEntityIdResolver.Uuid(1), _asha.Uuid), default);
        ticket.AssignedToEmployeeId.Should().Be(10);
    }

    [Fact]
    public async Task A_manager_nominates_only_their_own_reports()
    {
        var program = TrainingProgram.Create(CompanyId, "Excel", null, TrainingCategory.Technical, TrainingMode.Classroom, "Asha R", null,
            Today.AddDays(6), Today.AddDays(7), 5, true);
        program.Publish();
        var training = new Mock<ITrainingRepository>();
        training.Setup(t => t.GetDetailAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(program);
        var actors = new Mock<ITrainingActorResolver>();
        actors.Setup(a => a.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new TrainingActor(4, "Ravi K", false, false, new HashSet<int> { 10 }));
        var handler = new TrainingEnrollmentCommandHandlers(training.Object, actors.Object, _clock.Object, _unitOfWork.Object, Ids);

        (await handler.Handle(new NominateForTrainingCommand(FakeEntityIdResolver.Uuid(1), [U(10), U(11)], null), default)).Message.Should().Be(TrainingMessages.OnlyYourReports);
        (await handler.Handle(new NominateForTrainingCommand(FakeEntityIdResolver.Uuid(1), [U(10), Unknown], null), default)).Message.Should().Be(TrainingMessages.OnlyYourReports);
        program.Enrollments.Should().BeEmpty();
    }

    [Fact]
    public async Task Nobody_reviews_themselves_and_an_unknown_reviewer_does_not_clear_the_reviewer()
    {
        var appraisal = Appraisal.Create(CompanyId, 1, 10, 11);
        typeof(Appraisal).GetProperty(nameof(Appraisal.Cycle))!.SetValue(appraisal,
            PerformanceCycle.Create(CompanyId, "2026", Today.AddMonths(-6), Today, Today.AddDays(10)));
        var repository = new Mock<IPerformanceRepository>();
        repository.Setup(r => r.GetAppraisalAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(appraisal);
        var actors = new Mock<IPerformanceActorResolver>();
        actors.Setup(a => a.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new PerformanceActor(3, "Hana K", true, false));
        var handler = new AppraisalHandlers(repository.Object, _employees.Object, actors.Object, _tenant.Object, _clock.Object, _unitOfWork.Object, Ids);

        (await handler.Handle(new ChangeReviewerCommand(FakeEntityIdResolver.Uuid(1), U(10)), default)).Message.Should().Be(PerformanceMessages.NobodyReviewsThemselves);
        (await handler.Handle(new ChangeReviewerCommand(FakeEntityIdResolver.Uuid(1), Unknown), default)).Message.Should().Be(PerformanceMessages.ChooseEmployeeOfThisCompany);
        appraisal.ReviewerEmployeeId.Should().Be(11);
    }

    [Fact]
    public async Task Nobody_is_their_own_manager()
    {
        var handler = new UpdateEmployeeCommandHandler(_employees.Object, _unitOfWork.Object, new Mock<IMapper>().Object, Ids);

        var result = await handler.Handle(new UpdateEmployeeCommand(_asha.Uuid, "Asha", "K", null, new DateOnly(1990, 5, 1), Gender.Female,
            MaritalStatus.Single, _asha.Uuid, null), default);

        result.Message.Should().Be(EmployeeMessages.CannotBeOwnManager);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
