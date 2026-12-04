using MediatR;
using Workora.Application.Features.Documents.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Queries;

/// <summary>The caller's own documents.</summary>
public record GetMyDocumentsQuery() : IRequest<ApiResponse<EmployeeDocumentsDto>>;
