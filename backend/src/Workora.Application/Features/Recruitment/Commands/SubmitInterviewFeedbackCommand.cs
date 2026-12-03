using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>
/// Command to record feedback notes and rating score for an interview.
/// </summary>
public record SubmitInterviewFeedbackCommand(
    int Id,
    string Feedback,
    int Rating) : IRequest<ApiResponse<InterviewDto>>;
