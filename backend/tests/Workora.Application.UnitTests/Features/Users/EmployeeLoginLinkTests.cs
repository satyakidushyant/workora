using AutoMapper;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Users.Commands;
using Workora.Application.Features.Users.DTOs;
using Workora.Application.Features.Users.Handlers;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Users;

/// <summary>
/// A login can be linked to an employee who belongs to the organization, has not left and has no other login.
/// </summary>
public class EmployeeLoginLinkTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IMapper> _mapper = new();

    public EmployeeLoginLinkTests()
    {
        _users.Setup(r => r.IsEmailUniqueAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _hasher.Setup(h => h.HashPassword(It.IsAny<string>())).Returns("hash");
        _mapper.Setup(m => m.Map<UserDto>(It.IsAny<User>())).Returns(new UserDto());
    }

    private CreateUserCommandHandler Create() => new(_users.Object, new Mock<IRoleRepository>().Object, _employees.Object,
        new Mock<ICompanyRepository>().Object, new Mock<IUnitOfWork>().Object, _hasher.Object, _mapper.Object,
        new Mock<IUserCompanyAccessRepository>().Object, new Mock<ITenantContext>().Object, new Mock<ICurrentUserService>().Object,
        new FakeEntityIdResolver());

    private UpdateUserCommandHandler Update() => new(_users.Object, _mapper.Object, _employees.Object, new FakeEntityIdResolver());

    private static void Set(object o, string name, object? value) => o.GetType().GetProperty(name)!.SetValue(o, value);

    private Employee Person(int id, int? userId = null)
    {
        var e = Employee.Create(1, "E" + id, "Asha", "Rao", EmailAddress.Create($"e{id}@example.test"), null, "NID" + id,
            new DateOnly(1990, 5, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 15), 1, 1, 1, null, userId);
        Set(e, "Id", id);
        Set(e, "Uuid", FakeEntityIdResolver.Uuid(id));
        _employees.Setup(r => r.GetByUuidAsync(e.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(e);
        _employees.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(e);
        return e;
    }

    private User Login(int id, int? employeeId)
    {
        var u = User.Create(EmailAddress.Create($"u{id}@example.test"), "Asha", "Rao", "hash", employeeId);
        Set(u, "Id", id);
        _users.Setup(r => r.GetByUuidAsync(FakeEntityIdResolver.Uuid(id), It.IsAny<CancellationToken>())).ReturnsAsync(u);
        return u;
    }

    private static CreateUserCommand NewLogin(int employeeId) => new("asha@example.test", "Asha", "Rao", "Secret123!", FakeEntityIdResolver.Uuid(employeeId));

    [Fact]
    public async Task New_login_is_linked_to_the_employee()
    {
        var employee = Person(10);
        var result = await Create().Handle(NewLogin(10), CancellationToken.None);
        result.IsSuccess.Should().BeTrue();
        employee.UserId.Should().NotBeNull();
    }

    [Fact]
    public async Task Employee_who_already_has_a_login_cannot_get_another()
    {
        Person(10, userId: 7);
        var result = await Create().Handle(NewLogin(10), CancellationToken.None);
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(UserMessages.EmployeeAlreadyHasLogin);
        result.Errors.Should().Contain(e => e.Field == "employeeId");
        _users.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Employee_who_has_left_cannot_get_a_login()
    {
        Person(10).Resign(new DateOnly(2026, 11, 30), "Moved city");
        var result = await Create().Handle(NewLogin(10), CancellationToken.None);
        result.Message.Should().Be(UserMessages.EmployeeHasLeft);
        _users.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Unknown_employee_is_refused()
    {
        var result = await Create().Handle(NewLogin(99), CancellationToken.None);
        result.Message.Should().Be(UserMessages.EmployeeNotFound);
    }

    [Fact]
    public async Task Existing_login_is_linked_to_an_employee()
    {
        var user = Login(5, null);
        var employee = Person(10);
        var result = await Update().Handle(new UpdateUserCommand(FakeEntityIdResolver.Uuid(5), "Asha", "Rao", FakeEntityIdResolver.Uuid(10)), CancellationToken.None);
        result.IsSuccess.Should().BeTrue();
        user.EmployeeId.Should().Be(10);
        employee.UserId.Should().Be(5);
    }

    [Fact]
    public async Task Moving_the_link_frees_the_previous_employee()
    {
        var user = Login(5, 10);
        var previous = Person(10, userId: 5);
        var next = Person(11);
        (await Update().Handle(new UpdateUserCommand(FakeEntityIdResolver.Uuid(5), "Asha", "Rao", FakeEntityIdResolver.Uuid(11)), CancellationToken.None)).IsSuccess.Should().BeTrue();
        previous.UserId.Should().BeNull();
        next.UserId.Should().Be(5);
        user.EmployeeId.Should().Be(11);
    }

    [Fact]
    public async Task Unlinking_frees_the_employee()
    {
        var user = Login(5, 10);
        var previous = Person(10, userId: 5);
        (await Update().Handle(new UpdateUserCommand(FakeEntityIdResolver.Uuid(5), "Asha", "Rao", null), CancellationToken.None)).IsSuccess.Should().BeTrue();
        previous.UserId.Should().BeNull();
        user.EmployeeId.Should().BeNull();
    }

    [Fact]
    public async Task Cannot_link_to_an_employee_with_another_login()
    {
        var user = Login(5, null);
        Person(10, userId: 7);
        var result = await Update().Handle(new UpdateUserCommand(FakeEntityIdResolver.Uuid(5), "Asha", "Rao", FakeEntityIdResolver.Uuid(10)), CancellationToken.None);
        result.Message.Should().Be(UserMessages.EmployeeAlreadyHasLogin);
        user.EmployeeId.Should().BeNull();
    }

    [Fact]
    public async Task Saving_the_name_keeps_the_link_even_after_the_employee_left()
    {
        var user = Login(5, 10);
        Person(10, userId: 5).Resign(new DateOnly(2026, 11, 30), null);
        var result = await Update().Handle(new UpdateUserCommand(FakeEntityIdResolver.Uuid(5), "Asha", "R", FakeEntityIdResolver.Uuid(10)), CancellationToken.None);
        result.IsSuccess.Should().BeTrue();
        user.EmployeeId.Should().Be(10);
    }
}
