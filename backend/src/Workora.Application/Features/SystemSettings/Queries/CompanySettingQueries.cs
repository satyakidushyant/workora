using MediatR;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SystemSettings.Queries;

/// <summary>The active company's settings.</summary>
public sealed record GetCompanySettingsQuery : IRequest<ApiResponse<CompanySettingsDto>>;
