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

        var others = employee.BankDetails.Where(b => b.Uuid != request.Id).ToList();
        if (request.Id.HasValue)
        {
            var detail = employee.BankDetails.FirstOrDefault(b => b.Uuid == request.Id.Value);
            if (detail == null)
            {
                return ApiResponse<bool>.Fail(EmployeeMessages.BankAccountNotFound);
            }

            if (detail.IsPrimary && !request.IsPrimary && !others.Any(b => b.IsPrimary))
            {
                return ApiResponse<bool>.Fail(EmployeeMessages.ChooseAnotherPrimaryAccount);
            }

            detail.Update(request.BankName, request.AccountNumber, request.AccountHolderName, request.BranchCode, request.SwiftCode,
                request.IsPrimary || others.Count == 0);
            await _employeeRepository.UpsertBankDetailAsync(detail, cancellationToken);
        }
        else
        {
            var newDetail = EmployeeBankDetail.Create(
                employee.Id,
                request.BankName,
                request.AccountNumber,
                request.AccountHolderName,
                request.BranchCode,
                request.SwiftCode,
                request.IsPrimary || others.Count == 0);

            await _employeeRepository.UpsertBankDetailAsync(newDetail, cancellationToken);
        }

        // Salary goes to the primary account, so there is only ever one.
        if (request.IsPrimary)
        {
            foreach (var other in others.Where(b => b.IsPrimary))
            {
                other.StopBeingPrimary();
                await _employeeRepository.UpsertBankDetailAsync(other, cancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, EmployeeMessages.BankDetailsUpdated);
    }
}
