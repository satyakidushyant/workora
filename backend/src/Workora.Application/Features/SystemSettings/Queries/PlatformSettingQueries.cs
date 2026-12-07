using MediatR;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SystemSettings.Queries;

/// <summary>The platform defaults of the company settings that have one.</summary>
public sealed record GetPlatformSettingsQuery : IRequest<ApiResponse<CompanySettingsDto>>;
