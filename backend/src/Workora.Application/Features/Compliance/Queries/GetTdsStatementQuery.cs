using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>
/// Gets an employee's yearly salary and TDS statement. With <c>EmployeeId</c> null it is the signed-in employee's.
/// </summary>
public record GetTdsStatementQuery(Guid? EmployeeId, int? FinancialYear) : IRequest<ApiResponse<TdsStatementDto>>;
