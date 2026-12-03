using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Commands;

/// <summary>
/// Command to update the company logo URL.
/// </summary>
public record UploadCompanyLogoCommand(int? CompanyId, string LogoUrl) : IRequest<ApiResponse<bool>>;
