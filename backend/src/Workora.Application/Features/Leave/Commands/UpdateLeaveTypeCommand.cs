using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands;

/// <summary>
/// Command to update an existing leave type definition.
/// </summary>
public record UpdateLeaveTypeCommand(
    int Id,
    string Name,
    string Code,
    decimal AnnualQuota,
    bool RequiresHrApproval,
    bool AllowNegativeBalance,
    string? Description,
    bool IsActive = true) : IRequest<ApiResponse<LeaveTypeDto>>;
