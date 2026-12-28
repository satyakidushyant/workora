using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>Form 16 for a financial year as a PDF: an employee's (EmployeeId) or the signed-in employee's own (null).</summary>
public record DownloadForm16Query(Guid? EmployeeId, int? FinancialYear) : IRequest<ApiResponse<Form16File>>;
