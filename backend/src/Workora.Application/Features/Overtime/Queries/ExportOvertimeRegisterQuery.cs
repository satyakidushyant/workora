using MediatR;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Queries;

/// <summary>The active company's overtime pay register for a month as a CSV file.</summary>
public record ExportOvertimeRegisterQuery(int Year, int Month) : IRequest<ApiResponse<OvertimeRegisterFileDto>>;
