using AutoMapper;
using MediatR;
using Workora.Application.Features.Companies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Queries;

/// <summary>
/// Query to get the default or primary company profile.
/// </summary>
public record GetCompanyProfileQuery(int? CompanyId = null) : IRequest<ApiResponse<CompanyDto>>;
