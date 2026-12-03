using AutoMapper;
using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to disburse an approved payroll run.
/// </summary>
public record DisbursePayrollRunCommand(int Id) : IRequest<ApiResponse<PayrollRunDto>>;
