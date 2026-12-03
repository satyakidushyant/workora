using AutoMapper;
using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>
/// Command to publish an active job opening.
/// </summary>
public record PublishJobPostingCommand(int Id) : IRequest<ApiResponse<JobPostingDto>>;
