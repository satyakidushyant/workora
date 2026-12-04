using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Queries;

/// <summary>The caller's programs and the ones they can sign up for.</summary>
public record GetMyTrainingQuery : IRequest<ApiResponse<MyTrainingDto>>;
