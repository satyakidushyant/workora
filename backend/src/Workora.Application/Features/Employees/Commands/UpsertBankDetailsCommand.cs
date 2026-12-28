using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to create or update an employee's bank disbursement details.
/// </summary>
public record UpsertBankDetailsCommand(
    Guid EmployeeId,
    Guid? Id,
    string BankName,
    string AccountNumber,
    string AccountHolderName,
    string? BranchCode,
    string? SwiftCode,
    bool IsPrimary,
    string? CurrentPassword = null) : IRequest<ApiResponse<bool>>;
