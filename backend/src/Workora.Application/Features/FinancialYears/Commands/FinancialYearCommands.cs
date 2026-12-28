using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FinancialYears.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FinancialYears.Commands;

/// <summary>The fields of a financial year.</summary>
public interface IFinancialYearFields
{
    /// <summary>Name; empty for the usual name (FY 2026-27).</summary>
    string? Name { get; }

    /// <summary>First day: the 1st of a month.</summary>
    DateOnly StartDate { get; }

    /// <summary>Last day: the last day of a month, at most 15 months on.</summary>
    DateOnly EndDate { get; }
}

/// <summary>Adds a financial year to the active company; it becomes current when asked or when the company has none.</summary>
public sealed record CreateFinancialYearCommand(string? Name, DateOnly StartDate, DateOnly EndDate, bool MakeCurrent = false)
    : IFinancialYearFields, IRequest<ApiResponse<FinancialYearDto>>;

/// <summary>Changes an open year's name and dates.</summary>
public sealed record UpdateFinancialYearCommand(Guid Id, string? Name, DateOnly StartDate, DateOnly EndDate)
    : IFinancialYearFields, IRequest<ApiResponse<FinancialYearDto>>;

/// <summary>Makes an open year the current one.</summary>
public sealed record MakeFinancialYearCurrentCommand(Guid Id) : IRequest<ApiResponse<FinancialYearDto>>;

/// <summary>Closes a year that has ended; the current year hands over to the next one.</summary>
public sealed record CloseFinancialYearCommand(Guid Id) : IRequest<ApiResponse<FinancialYearDto>>, IPayrollCompanyCommand
{
    /// <inheritdoc />
    Guid? IPayrollCompanyCommand.LockedCompanyId => null;
}

/// <summary>Reopens the most recently closed year.</summary>
public sealed record ReopenFinancialYearCommand(Guid Id) : IRequest<ApiResponse<FinancialYearDto>>;

/// <summary>Removes an open year that is not current.</summary>
public sealed record DeleteFinancialYearCommand(Guid Id) : IRequest<ApiResponse<bool>>;
