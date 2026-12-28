using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.Handlers;
using Workora.Application.Features.Employees.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Employees;

/// <summary>Changing bank details needs the signed-in user's password again (NFR-SEC.6).</summary>
public class BankDetailsStepUpTests
{
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ICurrentUserService> _current = new();
    private readonly User _user = User.Create(EmailAddress.Create("hr@example.test"), "Hari", "Hr", "HASH");

    public BankDetailsStepUpTests()
    {
        _current.Setup(c => c.UserId).Returns(_user.Uuid);
        _users.Setup(r => r.GetByUuidAsync(_user.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(_user);
        _hasher.Setup(h => h.VerifyPassword("right", "HASH")).Returns(true);
        var employee = Employee.Create(1, "E1", "Esha", "K", EmailAddress.Create("esha@example.test"), null, "NID1",
            new DateOnly(1990, 5, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 15), 1, 1, 1, null, null);
        _employees.Setup(r => r.GetWithFullDetailsAsync(FakeEntityIdResolver.Uuid(7), It.IsAny<CancellationToken>())).ReturnsAsync(employee);
    }

    private static UpsertBankDetailsCommand Command(string? password) =>
        new(FakeEntityIdResolver.Uuid(7), null, "HDFC", "50100123456789", "Esha K", "HDFC0001234", null, true, password);

    private Task<Workora.Shared.Responses.ApiResponse<bool>> Send(string? password) =>
        new UpsertBankDetailsCommandHandler(_employees.Object, _unitOfWork.Object, _users.Object, _hasher.Object, _current.Object)
            .Handle(Command(password), CancellationToken.None);

    [Fact]
    public async Task The_right_password_saves_the_account()
    {
        var result = await Send("right");

        result.IsSuccess.Should().BeTrue();
        _employees.Verify(r => r.UpsertBankDetailAsync(It.IsAny<EmployeeBankDetail>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_wrong_password_saves_nothing_and_counts_as_a_failed_sign_in()
    {
        var result = await Send("wrong");

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "CurrentPassword" && e.Message == EmployeeMessages.PasswordNotCorrect);
        _employees.Verify(r => r.UpsertBankDetailAsync(It.IsAny<EmployeeBankDetail>(), It.IsAny<CancellationToken>()), Times.Never);
        _user.FailedLoginAttempts.Should().Be(1);
    }

    [Fact]
    public async Task A_locked_account_cannot_change_bank_details()
    {
        for (var i = 0; i < 10 && !_user.IsLockedOut; i++)
        {
            _user.RecordFailedLogin();
        }

        var result = await Send("right");

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(AuthMessages.AccountLocked);
        _employees.Verify(r => r.UpsertBankDetailAsync(It.IsAny<EmployeeBankDetail>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void The_password_is_required()
    {
        new UpsertBankDetailsCommandValidator().Validate(Command(null)).Errors
            .Should().Contain(e => e.PropertyName == "CurrentPassword" && e.ErrorMessage == EmployeeMessages.EnterPasswordForBankDetails);
    }
}
