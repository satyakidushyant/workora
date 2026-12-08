using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>Gets the active company's payroll approval chain and the roles a level may use.</summary>
public sealed record GetPayrollApprovalLevelsQuery : IRequest<ApiResponse<PayrollApprovalSetupDto>>;
