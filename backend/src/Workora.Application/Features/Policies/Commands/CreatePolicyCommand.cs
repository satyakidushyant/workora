using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>
/// Command to create a new corporate policy document.
/// </summary>
public record CreatePolicyCommand(
    int CompanyId,
    string Title,
    string Content,
    string Version,
    DateOnly EffectiveDate,
    bool RequiresAcknowledgment = true) : IRequest<ApiResponse<PolicyDto>>;
