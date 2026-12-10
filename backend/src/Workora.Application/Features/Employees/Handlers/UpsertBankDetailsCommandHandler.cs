using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="UpsertBankDetailsCommand"/>.
/// </summary>
public class UpsertBankDetailsCommandHandler : IRequestHandler<UpsertBankDetailsCommand, ApiResponse<bool>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserService _currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpsertBankDetailsCommandHandler"/> class.
    /// </summary>
    public UpsertBankDetailsCommandHandler(
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ICurrentUserService currentUser)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(UpsertBankDetailsCommand request, CancellationToken cancellationToken)
    {
        // Step-up (NFR-SEC.6): the signed-in user re-enters their own password; wrong tries count towards the sign-in lockout.
        var user = _currentUser.UserId is { } uuid
            ? await _userRepository.GetByUuidAsync(uuid, cancellationToken) ?? await _userRepository.GetPlatformUserAsync(uuid, cancellationToken)
            : null;
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedException(UserMessages.NotFound);
        }

        if (user.IsLockedOut)
        {
            return ApiResponse<bool>.Fail(AuthMessages.AccountLocked, [new FieldError(nameof(request.CurrentPassword), AuthMessages.AccountLocked)]);
        }

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword ?? string.Empty, user.PasswordHash))
        {
            user.RecordFailedLogin();
            _userRepository.Update(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Fail(EmployeeMessages.PasswordNotCorrect, [new FieldError(nameof(request.CurrentPassword), EmployeeMessages.PasswordNotCorrect)]);
        }

        if (user.FailedLoginAttempts > 0)
        {
            user.ResetFailedLogin();
            _userRepository.Update(user);
        }

        var employee = await _employeeRepository.GetWithFullDetailsAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(EmployeeMessages.NotFound);
        }

        if (request.Id.HasValue && request.Id.Value > 0)
        {
            var detail = employee.BankDetails.FirstOrDefault(b => b.Id == request.Id.Value);
            if (detail != null)
            {
                detail.Update(request.BankName, request.AccountNumber, request.AccountHolderName, request.BranchCode, request.SwiftCode, request.IsPrimary);
                await _employeeRepository.UpsertBankDetailAsync(detail, cancellationToken);
            }
        }
        else
        {
            var newDetail = EmployeeBankDetail.Create(
                request.EmployeeId,
                request.BankName,
                request.AccountNumber,
                request.AccountHolderName,
                request.BranchCode,
                request.SwiftCode,
                request.IsPrimary);

            await _employeeRepository.UpsertBankDetailAsync(newDetail, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, EmployeeMessages.BankDetailsUpdated);
    }
}
