using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Companies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Commands;

/// <summary>Uploads or replaces the active company's logo (FR-06.2).</summary>
/// <param name="File">A PNG or JPEG of up to 1 MB.</param>
public record SetCompanyLogoCommand(UploadedFile? File) : IRequest<ApiResponse<CompanyDto>>;

/// <summary>Removes the active company's logo.</summary>
public record RemoveCompanyLogoCommand : IRequest<ApiResponse<CompanyDto>>;
