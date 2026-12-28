using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Documents.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Queries;

/// <summary>
/// The company's documents: everything for HR, the company documents shown to everyone for holders of documents.view.
/// </summary>
public record GetDocumentsQuery : PagedQueryBase, IRequest<ApiResponse<DocumentPageDto>>
{
    /// <summary>Only this employee's documents.</summary>
    public Guid? EmployeeId { get; init; }

    /// <summary>Only company documents.</summary>
    public bool CompanyOnly { get; init; }

    /// <summary>Only this category.</summary>
    public DocumentCategory? Category { get; init; }

    /// <summary>Only this status.</summary>
    public DocumentStatus? Status { get; init; }

    /// <summary>Only expiring soon or expired documents.</summary>
    public DocumentExpiryFilter? Expiry { get; init; }
}
