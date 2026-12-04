using MediatR;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SystemSettings.Commands;

/// <summary>Changes some of the active company's settings; all of them are saved or none.</summary>
public sealed record UpdateCompanySettingsCommand(IReadOnlyList<CompanySettingValueDto>? Values) : IRequest<ApiResponse<CompanySettingsDto>>;
