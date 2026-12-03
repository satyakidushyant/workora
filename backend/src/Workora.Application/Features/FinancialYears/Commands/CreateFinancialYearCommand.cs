using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.FinancialYears.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FinancialYears.Commands;

/// <summary>
/// Command to create a new financial year.
/// </summary>
public record CreateFinancialYearCommand(
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsCurrent = false) : IRequest<ApiResponse<FinancialYearDto>>;
