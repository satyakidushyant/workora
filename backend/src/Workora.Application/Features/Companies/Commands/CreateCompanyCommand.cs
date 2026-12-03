using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Companies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Commands;

/// <summary>
/// Creates another company (legal entity) in the current organization
/// (<c>POST /api/v1/companies</c>, permission <c>company.create</c>, plan company limit).
/// </summary>
public record CreateCompanyCommand(
    string Name,
    string Code,
    string? RegistrationNumber = null,
    string? TaxId = null,
    string? Email = null,
    string? Phone = null,
    string? Website = null,
    int FiscalYearStartMonth = 4,
    string Currency = "INR",
    string? Address = null) : IRequest<ApiResponse<CompanyDto>>;
