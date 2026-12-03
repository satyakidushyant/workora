using AutoMapper;
using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to approve a calculated payroll run.
/// </summary>
public record ApprovePayrollRunCommand(int Id) : IRequest<ApiResponse<PayrollRunDto>>;
