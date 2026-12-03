using FluentValidation;
using MediatR;
using Workora.Application.Features.Holidays.Common;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Commands;

/// <summary>
/// Command to bulk import holiday calendar entries.
/// </summary>
public record BulkImportHolidaysCommand(List<BulkHolidayItem> Holidays) : IRequest<ApiResponse<int>>;
