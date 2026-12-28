using System.Reflection;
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
    private readonly Employee _employee;
    private readonly User _user = User.Create(EmailAddress.Create("hr@example.test"), "Hari", "Hr", "HASH");

    public BankDetailsStepUpTests()
    {
        _current.Setup(c => c.UserId).Returns(_user.Uuid);
        _users.Setup(r => r.GetByUuidAsync(_user.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(_user);
        _hasher.Setup(h => h.VerifyPassword("right", "HASH")).Returns(true);
        _employee = Employee.Create(1, "E1", "Esha", "K", EmailAddress.Create("esha@example.test"), null, "NID1",
            new DateOnly(1990, 5, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 15), 1, 1, 1, null, null);
        _employees.Setup(r => r.GetWithFullDetailsAsync(FakeEntityIdResolver.Uuid(7), It.IsAny<CancellationToken>())).ReturnsAsync(_employee);
    }

    private static UpsertBankDetailsCommand Command(string? password, Guid? id = null, bool primary = true) =>
        new(FakeEntityIdResolver.Uuid(7), id, "HDFC", "50100123456789", "Esha K", "HDFC0001234", null, primary, password);

    private EmployeeBankDetail Account(bool primary)
    {
        var account = EmployeeBankDetail.Create(1, "SBI", "111", "Esha K", isPrimary: primary);
        ((List<EmployeeBankDetail>)typeof(Employee).GetField("_bankDetails", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_employee)!).Add(account);
        return account;
    }

    private Task<Workora.Shared.Responses.ApiResponse<bool>> Send(string? password, Guid? id = null, bool primary = true) =>
        new UpsertBankDetailsCommandHandler(_employees.Object, _unitOfWork.Object, _users.Object, _hasher.Object, _current.Object)
            .Handle(Command(password, id, primary), CancellationToken.None);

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
    public async Task A_new_primary_account_takes_the_salary_from_the_old_one()
    {
        var old = Account(primary: true);

        (await Send("right")).IsSuccess.Should().BeTrue();

        old.IsPrimary.Should().BeFalse();
        _employees.Verify(r => r.UpsertBankDetailAsync(old, It.IsAny<CancellationToken>()), Times.Once);
        _employees.Verify(r => r.UpsertBankDetailAsync(It.Is<EmployeeBankDetail>(b => b.IsPrimary && b.AccountNumber == "50100123456789"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Making_another_account_primary_leaves_one()
    {
        var (first, second) = (Account(primary: true), Account(primary: false));

        (await Send("right", second.Uuid)).IsSuccess.Should().BeTrue();

        (first.IsPrimary, second.IsPrimary).Should().Be((false, true));
    }

    [Fact]
    public async Task A_second_account_that_is_not_primary_changes_nothing_for_the_first()
    {
        var first = Account(primary: true);

        (await Send("right", primary: false)).IsSuccess.Should().BeTrue();

        first.IsPrimary.Should().BeTrue();
    }

    [Fact]
    public async Task The_only_account_is_primary()
    {
        await Send("right", primary: false);

        _employees.Verify(r => r.UpsertBankDetailAsync(It.Is<EmployeeBankDetail>(b => b.IsPrimary), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task The_salary_account_cannot_be_unticked_without_choosing_another()
    {
        var first = Account(primary: true);
        Account(primary: false);

        (await Send("right", first.Uuid, primary: false)).Message.Should().Be(EmployeeMessages.ChooseAnotherPrimaryAccount);

        first.IsPrimary.Should().BeTrue();
        first.AccountNumber.Should().Be("111");
    }

    [Fact]
    public async Task An_unknown_account_is_refused_not_reported_as_saved()
    {
        var first = Account(primary: true);

        var result = await Send("right", Guid.NewGuid());

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(EmployeeMessages.BankAccountNotFound);
        first.IsPrimary.Should().BeTrue();
        _employees.Verify(r => r.UpsertBankDetailAsync(It.IsAny<EmployeeBankDetail>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void The_password_is_required()
    {
        new UpsertBankDetailsCommandValidator().Validate(Command(null)).Errors
            .Should().Contain(e => e.PropertyName == "CurrentPassword" && e.ErrorMessage == EmployeeMessages.EnterPasswordForBankDetails);
    }
}
