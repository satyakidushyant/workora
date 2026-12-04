using MediatR;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Commands;

/// <summary>Adds many holidays to the active company; ones that clash with a holiday already there are skipped and listed.</summary>
public record ImportHolidaysCommand(IReadOnlyList<HolidayRequest> Holidays) : IRequest<ApiResponse<HolidayImportResultDto>>;
