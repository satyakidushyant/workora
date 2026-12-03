using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Documents.DTOs;
using Workora.Application.Features.Documents.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Handlers;

/// <summary>
/// Handler for <see cref="DownloadDocumentQuery"/>.
/// </summary>
public class DownloadDocumentQueryHandler : IRequestHandler<DownloadDocumentQuery, ApiResponse<DocumentDownloadDto>>
{
    private readonly IGenericRepository<Document> _documentRepository;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="DownloadDocumentQueryHandler"/> class.
    /// </summary>
    public DownloadDocumentQueryHandler(IGenericRepository<Document> documentRepository, ITenantContext tenantContext)
    {
        _documentRepository = documentRepository;
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Handles retrieval of document download metadata.
    /// </summary>
    public async Task<ApiResponse<DocumentDownloadDto>> Handle(DownloadDocumentQuery request, CancellationToken cancellationToken)
    {
        // MT-P-03: document files are not opened in support mode without superadmin.tenant.sensitive.
        if (!_tenantContext.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted,
                "Document files are not available in support mode without the sensitive-data permission.");
        }

        var doc = await _documentRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (doc == null)
        {
            return ApiResponse<DocumentDownloadDto>.Fail(ResponseMessage.DocumentNotFound.GetDescription());
        }

        var dto = new DocumentDownloadDto
        {
            DocumentId = doc.Id,
            FileName = doc.FileName,
            ContentType = doc.ContentType,
            DownloadUrl = doc.FilePath
        };

        return ApiResponse<DocumentDownloadDto>.Success(dto, ResponseMessage.DocumentDownloadLinkGenerated.GetDescription());
    }
}
