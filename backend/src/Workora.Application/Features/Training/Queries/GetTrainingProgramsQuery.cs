using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Training.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Queries;

/// <summary>A page of the active company's programs and the headline numbers.</summary>
public record GetTrainingProgramsQuery : PagedQueryBase, IRequest<ApiResponse<TrainingProgramPageDto>>
{
    /// <summary>One status.</summary>
    public TrainingProgramStatus? Status { get; init; }

    /// <summary>One category.</summary>
    public TrainingCategory? Category { get; init; }

    /// <summary>Only drafts and open programs that have not ended.</summary>
    public bool UpcomingOnly { get; init; }
}
