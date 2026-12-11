using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Commands;

/// <summary>Removes a holiday of the active company. Leave already taken is not counted again.</summary>
public record DeleteHolidayCommand(Guid Id) : IRequest<ApiResponse<bool>>;
