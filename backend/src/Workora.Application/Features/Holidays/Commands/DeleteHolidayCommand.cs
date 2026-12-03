using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Commands;

/// <summary>
/// Command to delete a holiday definition.
/// </summary>
public record DeleteHolidayCommand(int Id) : IRequest<ApiResponse<bool>>;
