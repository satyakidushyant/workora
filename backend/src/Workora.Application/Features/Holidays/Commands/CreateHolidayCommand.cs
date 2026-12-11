using MediatR;
using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Commands;

/// <summary>Adds a holiday to the active company, for everyone or one branch.</summary>
public record CreateHolidayCommand(string Name, DateOnly Date, HolidayType Type, Guid? BranchId, string? Description)
    : IRequest<ApiResponse<HolidayDto>>, IHolidayFields;
