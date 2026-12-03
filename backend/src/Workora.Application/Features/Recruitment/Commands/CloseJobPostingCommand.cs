using AutoMapper;
using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>
/// Command to close a job opening.
/// </summary>
public record CloseJobPostingCommand(int Id) : IRequest<ApiResponse<JobPostingDto>>;
