using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Queries;

/// <summary>Team tasks: the company's for HR, direct reports' and those the caller assigned for others.</summary>
public record GetTeamTasksQuery : PagedQueryBase, IRequest<ApiResponse<TaskPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>One status.</summary>
    public TaskItemStatus? Status { get; init; }

    /// <summary>Only to do, in progress and in review (ignored when Status is set).</summary>
    public bool OpenOnly { get; init; }

    /// <summary>Only open tasks past their due date.</summary>
    public bool OverdueOnly { get; init; }

    /// <summary>One priority.</summary>
    public TaskPriority? Priority { get; init; }

    /// <summary>One assignee.</summary>
    public int? AssigneeId { get; init; }
}
