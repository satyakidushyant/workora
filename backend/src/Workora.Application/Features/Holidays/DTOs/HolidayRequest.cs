using Workora.Application.Features.Holidays.Common;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Holidays.DTOs;

/// <summary>A holiday as sent to change one or in an import.</summary>
public record HolidayRequest(string Name, DateOnly Date, HolidayType Type, Guid? BranchId, string? Description) : IHolidayFields;
