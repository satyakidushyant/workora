using FluentValidation;
using MediatR;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Holidays.Common;

/// <summary>
/// Model for a single holiday row in a bulk import payload.
/// </summary>
public record BulkHolidayItem(
    string Name,
    DateOnly Date,
    HolidayType Type,
    int? BranchId,
    int CompanyId);
