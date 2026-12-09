using MediatR;
using Workora.Application.Features.TextMessages.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.TextMessages.Queries;

/// <summary>Whether texts go out for the active company.</summary>
public sealed record GetSmsStatusQuery : IRequest<ApiResponse<SmsStatusDto>>;

/// <summary>The active company's texts, newest first.</summary>
public sealed record GetSmsLogQuery(SmsStatus? Status = null, string? SearchTerm = null, int PageNumber = 1, int PageSize = 20)
    : IRequest<ApiResponse<OutboundSmsPageDto>>;
