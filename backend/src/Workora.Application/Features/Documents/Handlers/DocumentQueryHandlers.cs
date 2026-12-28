using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Documents.Common;
using Workora.Application.Features.Documents.DTOs;
using Workora.Application.Features.Documents.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Handlers;

/// <summary>Handler for reading documents and their files.</summary>
public class DocumentQueryHandlers :
    IRequestHandler<GetDocumentsQuery, ApiResponse<DocumentPageDto>>,
    IRequestHandler<GetDocumentQuery, ApiResponse<DocumentDto>>,
    IRequestHandler<GetDocumentFileQuery, ApiResponse<DocumentFile>>,
    IRequestHandler<GetEmployeeDocumentsQuery, ApiResponse<EmployeeDocumentsDto>>,
    IRequestHandler<GetMyDocumentsQuery, ApiResponse<EmployeeDocumentsDto>>
{
    private readonly IDocumentRepository _documents;
    private readonly IEmployeeRepository _employees;
    private readonly IDocumentActorResolver _actors;
    private readonly IFileStorageService _storage;
    private readonly IDateTimeProvider _clock;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public DocumentQueryHandlers(IDocumentRepository documents, IEmployeeRepository employees, IDocumentActorResolver actors, IFileStorageService storage,
        IDateTimeProvider clock, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _documents = documents;
        _employees = employees;
        _actors = actors;
        _storage = storage;
        _clock = clock;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private async Task<EmployeeDocumentsDto> EmployeeDocumentsAsync(int employeeId, DocumentActor actor, CancellationToken cancellationToken)
    {
        var today = Today;
        var documents = await _documents.GetForEmployeeAsync(employeeId, cancellationToken);
        return new EmployeeDocumentsDto(documents.Select(d => DocumentDto.From(d, actor, today)).ToList(), actor.CanUploadFor(employeeId));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DocumentPageDto>> Handle(GetDocumentsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!(actor.CanView || actor.CanManage) || companyId == null) return ApiResponse<DocumentPageDto>.Fail(DocumentMessages.ActionNotAllowed);

        var today = Today;
        // Without documents.manage only the company documents shown to everyone are listed.
        var (items, total) = await _documents.GetPagedAsync(companyId.Value, sharedOnly: !actor.CanManage, request.CompanyOnly,
            actor.CanManage ? await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken) : null, request.Category, request.Status, request.Expiry, request.SearchTerm,
            today, DocumentLimits.ExpiringWithinDays, request.PageNumber, request.PageSize, cancellationToken);
        var counts = actor.CanManage
            ? await _documents.CountAsync(companyId.Value, today, DocumentLimits.ExpiringWithinDays, cancellationToken)
            : (0, 0, 0, 0);
        return ApiResponse<DocumentPageDto>.Success(new DocumentPageDto(
            items.Select(d => DocumentDto.From(d, actor, today)).ToList(), total, request.PageNumber, request.PageSize,
            new DocumentCountsDto(counts.Item1, counts.Item2, counts.Item3, counts.Item4)));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DocumentDto>> Handle(GetDocumentQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var document = await _documents.GetDetailAsync(request.Id, cancellationToken);
        if (document == null || !actor.CanSee(document)) return ApiResponse<DocumentDto>.Fail(DocumentMessages.NotFound);
        return ApiResponse<DocumentDto>.Success(DocumentDto.From(document, actor, Today));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DocumentFile>> Handle(GetDocumentFileQuery request, CancellationToken cancellationToken)
    {
        // MT-P-03: document files are not opened in support mode without superadmin.tenant.sensitive.
        if (!_tenant.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted, DocumentMessages.DocumentFilesAreNotAvailableIn);
        }

        var actor = await _actors.ResolveAsync(cancellationToken);
        var document = await _documents.GetDetailAsync(request.Id, cancellationToken);
        if (document == null || !actor.CanSee(document)) return ApiResponse<DocumentFile>.Fail(DocumentMessages.NotFound);

        var stream = await _storage.OpenReadAsync(document.FileKey, cancellationToken);
        return stream == null
            ? ApiResponse<DocumentFile>.Fail(DocumentMessages.NotFound)
            : ApiResponse<DocumentFile>.Success(new DocumentFile(stream, document.FileName, document.ContentType));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeDocumentsDto>> Handle(GetEmployeeDocumentsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var employee = await _employees.GetByUuidAsync(request.EmployeeId, cancellationToken);
        var allowed = employee != null && employee.CompanyId == _tenant.ResolveCompanyId() && (actor.CanManage || actor.EmployeeId == employee.Id);
        if (!allowed) return ApiResponse<EmployeeDocumentsDto>.Fail(DocumentMessages.ActionNotAllowed);
        return ApiResponse<EmployeeDocumentsDto>.Success(await EmployeeDocumentsAsync(employee!.Id, actor, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeDocumentsDto>> Handle(GetMyDocumentsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (!actor.EmployeeId.HasValue) return ApiResponse<EmployeeDocumentsDto>.Fail(DocumentMessages.NotLinked);
        return ApiResponse<EmployeeDocumentsDto>.Success(await EmployeeDocumentsAsync(actor.EmployeeId.Value, actor, cancellationToken));
    }
}
