using MediatR;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SystemSettings.Commands;

/// <summary>Changes some platform defaults; a null value goes back to the built-in default. All are saved or none.</summary>
public sealed record UpdatePlatformSettingsCommand(IReadOnlyList<CompanySettingValueDto>? Values) : IRequest<ApiResponse<CompanySettingsDto>>;
