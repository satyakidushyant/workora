using FluentAssertions;
using Moq;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.AuditLogs.Common;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.Handlers;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Authentication.Commands.Login;

public class LoginCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IRoleRepository> _roleRepositoryMock;
    private readonly Mock<IPermissionRepository> _permissionRepositoryMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly Mock<ITokenService> _tokenServiceMock;
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ITenantContextSetter> _tenantContextMock;
    private readonly Mock<ITenantSnapshotProvider> _tenantSnapshotsMock;
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _roleRepositoryMock = new Mock<IRoleRepository>();
        _permissionRepositoryMock = new Mock<IPermissionRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher>();
        _tokenServiceMock = new Mock<ITokenService>();
        _refreshTokenRepositoryMock = new Mock<IRefreshTokenRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _tenantContextMock = new Mock<ITenantContextSetter>();
        _tenantSnapshotsMock = new Mock<ITenantSnapshotProvider>();
        _auditLogsMock = new Mock<IAuditLogRepository>();

        _handler = new LoginCommandHandler(
            _userRepositoryMock.Object,
            _roleRepositoryMock.Object,
            _permissionRepositoryMock.Object,
            _passwordHasherMock.Object,
            _tokenServiceMock.Object,
            _refreshTokenRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _tenantContextMock.Object,
            _tenantSnapshotsMock.Object,
            _auditLogsMock.Object,
            Mock.Of<IClientInfo>(c => c.IpAddress == "10.0.0.1" && c.UserAgent == "tests"),
            _alertsMock.Object);
    }

    private readonly Mock<IAuditLogRepository> _auditLogsMock;
    private readonly Mock<ISignInAlerts> _alertsMock = new();

    private void VerifySignIn(bool success, string details, int? userId = null) =>
        _auditLogsMock.Verify(a => a.AddSignInAsync(It.Is<LoginAuditLog>(l => l.IsSuccess == success && l.Details == details && l.UserId == userId
            && l.IpAddress == "10.0.0.1" && l.UserAgent == "tests"), It.IsAny<CancellationToken>()), Times.Once);

    [Fact]
    public async Task Handle_GivenValidCredentials_ReturnsAuthResult()
    {
        // Arrange
        var command = new LoginCommand("test@example.com", "Password123!");
        var user = User.Create(EmailAddress.Create("test@example.com"), "John", "Doe", "hashed_password");

        _userRepositoryMock.Setup(repo => repo.GetByEmailAsync(It.Is<EmailAddress>(e => e.Value == command.Email), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _passwordHasherMock.Setup(hasher => hasher.VerifyPassword(command.Password, user.PasswordHash))
            .Returns(true);

        _tokenServiceMock.Setup(ts => ts.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>(), It.IsAny<TokenTenantClaims?>(), It.IsAny<Guid>()))
            .Returns("access_token");

        _tokenServiceMock.Setup(ts => ts.GenerateRefreshToken())
            .Returns("refresh_token");

        _tokenServiceMock.Setup(ts => ts.HashToken("refresh_token"))
            .Returns("hashed_refresh_token");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.AccessToken.Should().Be("access_token");
        result.Data!.RefreshToken.Should().Be("refresh_token");

        _userRepositoryMock.Verify(repo => repo.Update(It.Is<User>(u => u.FailedLoginAttempts == 0)), Times.Once);
        _refreshTokenRepositoryMock.Verify(repo => repo.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _tenantContextMock.Verify(t => t.SetSystem(), Times.Once);
        _tokenServiceMock.Verify(ts => ts.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>(), null, It.IsAny<Guid>()), Times.Once);
    }

    [Fact]
    public async Task Handle_GivenInvalidEmail_ThrowsUnauthorizedException()
    {
        // Arrange
        var command = new LoginCommand("wrong@example.com", "Password123!");

        _userRepositoryMock.Setup(repo => repo.GetByEmailAsync(It.Is<EmailAddress>(e => e.Value == command.Email), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedException>();
        exception.WithMessage(AuthMessages.InvalidCredentials);
        VerifySignIn(false, AuditLimits.SignInUnknownEmail);
        _unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_GivenInvalidPassword_ThrowsUnauthorizedExceptionAndIncrementsFailedAttempts()
    {
        // Arrange
        var command = new LoginCommand("test@example.com", "WrongPassword!");
        var user = User.Create(EmailAddress.Create("test@example.com"), "John", "Doe", "hashed_password");

        _userRepositoryMock.Setup(repo => repo.GetByEmailAsync(It.Is<EmailAddress>(e => e.Value == command.Email), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _passwordHasherMock.Setup(hasher => hasher.VerifyPassword(command.Password, user.PasswordHash))
            .Returns(false);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedException>();
        exception.WithMessage(AuthMessages.InvalidCredentials);

        user.FailedLoginAttempts.Should().Be(1);
        _userRepositoryMock.Verify(repo => repo.Update(user), Times.Once);
        _unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        VerifySignIn(false, AuditLimits.SignInWrongPassword, user.Id);
        _alertsMock.Verify(a => a.AccountLockedAsync(It.IsAny<User>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_GivenTheWrongPasswordThatLocksTheAccount_AlertsOnceBeforeSaving()
    {
        var command = new LoginCommand("test@example.com", "WrongPassword!");
        var user = User.Create(EmailAddress.Create("test@example.com"), "John", "Doe", "hashed_password");
        for (var i = 1; i < SignInLimits.MaxFailedAttempts; i++) user.RecordFailedLogin();
        _userRepositoryMock.Setup(repo => repo.GetByEmailAsync(It.Is<EmailAddress>(e => e.Value == command.Email), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasherMock.Setup(hasher => hasher.VerifyPassword(command.Password, user.PasswordHash)).Returns(false);
        var order = new List<string>();
        _alertsMock.Setup(a => a.AccountLockedAsync(user, "10.0.0.1", "tests", It.IsAny<CancellationToken>())).Callback(() => order.Add("alert"));
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).Callback(() => order.Add("save")).ReturnsAsync(1);

        var act = async () => await _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
        user.IsLockedOut.Should().BeTrue();
        order.Should().Equal("alert", "save");
    }

    [Fact]
    public async Task Handle_GivenTenantUser_IssuesTokenWithTenantAndEmployeeCompany()
    {
        // Arrange
        var command = new LoginCommand("hr@acme.com", "Password123!");
        var user = User.Create(EmailAddress.Create("hr@acme.com"), "Asha", "Rao", "hashed_password");
        user.AssignTenant(7);

        var tenantUuid = Guid.NewGuid();
        var firstCompany = new TenantCompanyInfo(10, Guid.NewGuid(), "ACME", "Acme India", true);
        var employeeCompany = new TenantCompanyInfo(11, Guid.NewGuid(), "ACMEUS", "Acme US", true);
        var tenant = new TenantInfo(7, tenantUuid, "ACME", "Acme", TenantStatus.Active, new[] { firstCompany, employeeCompany });

        _userRepositoryMock.Setup(repo => repo.GetByEmailAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasherMock.Setup(hasher => hasher.VerifyPassword(command.Password, user.PasswordHash)).Returns(true);
        _tenantSnapshotsMock.Setup(s => s.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(tenant);
        _tenantSnapshotsMock.Setup(s => s.GetUserAccessAsync(user.Uuid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserAccessInfo(user.Id, 7, 11, Array.Empty<CompanyGrant>()));
        _tokenServiceMock.Setup(ts => ts.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>(), It.IsAny<TokenTenantClaims?>(), It.IsAny<Guid>()))
            .Returns("access_token");
        _tokenServiceMock.Setup(ts => ts.GenerateRefreshToken()).Returns("refresh_token");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _tokenServiceMock.Verify(ts => ts.GenerateAccessToken(
            user,
            It.IsAny<IEnumerable<string>>(),
            It.IsAny<IEnumerable<string>>(),
            It.Is<TokenTenantClaims?>(c => c != null && c.TenantUuid == tenantUuid && c.CompanyUuid == employeeCompany.Uuid),
            It.IsAny<Guid>()), Times.Once);
        _refreshTokenRepositoryMock.Verify(repo => repo.AddAsync(It.Is<RefreshToken>(t => t.TenantId == 7 && t.CreatedByIp == "10.0.0.1"), It.IsAny<CancellationToken>()), Times.Once);
        _auditLogsMock.Verify(a => a.AddSignInAsync(It.Is<LoginAuditLog>(l => l.IsSuccess && l.TenantId == 7 && l.Details == AuditLimits.SignInOk),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_GivenDeactivatedUser_RejectsSignInAndRecordsTheAttempt()
    {
        // Arrange
        var command = new LoginCommand("hr@acme.com", "Password123!");
        var user = User.Create(EmailAddress.Create("hr@acme.com"), "Asha", "Rao", "hashed_password");
        user.Deactivate();

        _userRepositoryMock.Setup(repo => repo.GetByEmailAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasherMock.Setup(hasher => hasher.VerifyPassword(command.Password, user.PasswordHash)).Returns(true);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<UnauthorizedException>()).Which.Message.Should().Be(AuthMessages.AccountDeactivated);
        VerifySignIn(false, AuditLimits.SignInDeactivated, user.Id);
    }

    [Theory]
    [InlineData(TenantStatus.Suspended, TenancyErrorCodes.TenantSuspended)]
    [InlineData(TenantStatus.Cancelled, TenancyErrorCodes.TenantCancelled)]
    public async Task Handle_GivenBlockedTenant_RejectsSignInAndRecordsOnlyTheAttempt(TenantStatus status, string expectedCode)
    {
        // Arrange
        var command = new LoginCommand("hr@acme.com", "Password123!");
        var user = User.Create(EmailAddress.Create("hr@acme.com"), "Asha", "Rao", "hashed_password");
        user.AssignTenant(7);

        _userRepositoryMock.Setup(repo => repo.GetByEmailAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasherMock.Setup(hasher => hasher.VerifyPassword(command.Password, user.PasswordHash)).Returns(true);
        _tenantSnapshotsMock.Setup(s => s.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantInfo(7, Guid.NewGuid(), "ACME", "Acme", status, Array.Empty<TenantCompanyInfo>()));

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<TenantAccessException>();
        exception.Which.ErrorCode.Should().Be(expectedCode);
        exception.Which.StatusCode.Should().Be(403);
        _userRepositoryMock.Verify(repo => repo.Update(user), Times.Never);
        _unitOfWorkMock.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        VerifySignIn(false, AuditLimits.SignInBlocked, user.Id);
    }
}
