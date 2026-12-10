using MediatR;
using Workora.Application.Features.Companies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Queries;

/// <summary>The active company's logo file.</summary>
public record GetCompanyLogoQuery : IRequest<ApiResponse<CompanyLogoFile>>;
