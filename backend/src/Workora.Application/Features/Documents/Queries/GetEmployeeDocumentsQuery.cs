using MediatR;
using Workora.Application.Features.Documents.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Queries;

/// <summary>An employee's documents, for HR and the employee.</summary>
public record GetEmployeeDocumentsQuery(Guid EmployeeId) : IRequest<ApiResponse<EmployeeDocumentsDto>>;
