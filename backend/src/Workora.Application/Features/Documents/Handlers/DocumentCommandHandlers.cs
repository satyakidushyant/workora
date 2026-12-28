using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Documents.Commands;
using Workora.Application.Features.Documents.Common;
using Workora.Application.Features.Documents.DTOs;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Documents.Handlers;

/// <summary>Handler for uploading, changing, checking and deleting documents.</summary>
public class DocumentCommandHandlers :
    IRequestHandler<UploadDocumentCommand, ApiResponse<DocumentDto>>,
    IRequestHandler<UpdateDocumentCommand, ApiResponse<DocumentDto>>,
    IRequestHandler<ReplaceDocumentFileCommand, ApiResponse<DocumentDto>>,
    IRequestHandler<ReviewDocumentCommand, ApiResponse<DocumentDto>>,
    IRequestHandler<DeleteDocumentCommand, ApiResponse<bool>>
{
    private readonly IDocumentRepository _documents;
    private readonly IEmployeeRepository _employees;
    private readonly IDocumentActorResolver _actors;
    private readonly IFileStorageService _storage;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotifier _notifier;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public DocumentCommandHandlers(IDocumentRepository documents, IEmployeeRepository employees, IDocumentActorResolver actors, IFileStorageService storage,
        IDateTimeProvider clock, IUnitOfWork unitOfWork, ITenantContext tenant, INotifier notifier, IEntityIdResolver ids)
    {
        _ids = ids;
        _documents = documents;
        _employees = employees;
        _actors = actors;
        _storage = storage;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<DocumentDto> NotFound() => ApiResponse<DocumentDto>.Fail(DocumentMessages.NotFound);

    private static ApiResponse<DocumentDto> NotAllowed() => ApiResponse<DocumentDto>.Fail(DocumentMessages.ActionNotAllowed);

    private static ApiResponse<DocumentDto> FieldFail(string field, string message) =>
        ApiResponse<DocumentDto>.Fail(message, new List<FieldError> { new(field, message) });

    private async Task<ApiResponse<DocumentDto>> SavedAsync(Document document, DocumentActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _documents.GetDetailAsync(document.Id, cancellationToken);
        return ApiResponse<DocumentDto>.Success(DocumentDto.From(saved!, actor, Today), message);
    }

    private async Task<(Document? Document, DocumentActor Actor)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var document = await _documents.GetDetailAsync(id, cancellationToken);
        return (document != null && actor.CanSee(document) ? document : null, actor);
    }

    /// <summary>Stores the file; returns its key, the name to show and the content type to serve it with.</summary>
    private async Task<(string Key, string Name, string ContentType)> StoreAsync(UploadedFile file, CancellationToken cancellationToken)
    {
        var contentType = DocumentLimits.FileTypes[Path.GetExtension(file.FileName).ToLowerInvariant()];
        var key = await _storage.UploadAsync(file.Content, file.FileName, DocumentLimits.StorageModule, cancellationToken);
        return (key, Path.GetFileName(file.FileName), contentType);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DocumentDto>> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        // An employee the caller cannot see becomes NoMatch, never null: null means a company document.
        var employeeId = await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken);
        if (companyId == null || !actor.CanUploadFor(employeeId)) return NotAllowed();
        if (employeeId.HasValue)
        {
            var employee = await _employees.GetByIdAsync(employeeId.Value, cancellationToken);
            if (employee == null || employee.CompanyId != companyId) return FieldFail("employeeId", DocumentMessages.EmployeeNotFound);
        }

        var (key, name, contentType) = await StoreAsync(request.File!, cancellationToken);
        Document document;
        try
        {
            document = Document.Create(companyId.Value, employeeId, request.Title, request.Category, request.IssueDate, request.ExpiryDate,
                request.IsShared, key, name, contentType, request.File!.Length, actor.Name, actor.UploadsVerified(employeeId), _clock.UtcNow);
        }
        catch (DomainException e)
        {
            await _storage.DeleteAsync(key, cancellationToken);
            return ApiResponse<DocumentDto>.Fail(e.Message);
        }
        await _documents.AddAsync(document, cancellationToken);
        return await SavedAsync(document, actor, DocumentMessages.Uploaded, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DocumentDto>> Handle(UpdateDocumentCommand request, CancellationToken cancellationToken)
    {
        var (document, actor) = await LoadAsync(request.Id, cancellationToken);
        if (document == null) return NotFound();
        if (!actor.Actions(document).Edit) return NotAllowed();
        try
        {
            document.Update(request.Title, request.Category, request.IssueDate, request.ExpiryDate, request.IsShared, byEmployee: !actor.CanManage);
        }
        catch (DomainException e)
        {
            return ApiResponse<DocumentDto>.Fail(e.Message);
        }
        return await SavedAsync(document, actor, DocumentMessages.Saved, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DocumentDto>> Handle(ReplaceDocumentFileCommand request, CancellationToken cancellationToken)
    {
        var (document, actor) = await LoadAsync(request.Id, cancellationToken);
        if (document == null) return NotFound();
        if (!actor.Actions(document).ReplaceFile) return NotAllowed();

        // The old file is kept: it may be needed for an audit.
        var (key, name, contentType) = await StoreAsync(request.File!, cancellationToken);
        document.ReplaceFile(key, name, contentType, request.File!.Length, actor.Name, actor.UploadsVerified(document.EmployeeId), _clock.UtcNow);
        return await SavedAsync(document, actor, DocumentMessages.FileReplaced, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DocumentDto>> Handle(ReviewDocumentCommand request, CancellationToken cancellationToken)
    {
        var (document, actor) = await LoadAsync(request.Id, cancellationToken);
        if (document == null) return NotFound();
        var actions = actor.Actions(document);
        if (request.Verify ? !actions.Verify : !actions.Reject) return NotAllowed();
        try
        {
            if (request.Verify) document.Verify(actor.Name, _clock.UtcNow);
            else document.Reject(request.Reason!, actor.Name, _clock.UtcNow);
        }
        catch (DomainException e)
        {
            return ApiResponse<DocumentDto>.Fail(e.Message);
        }

        if (document.EmployeeId.HasValue)
        {
            await _notifier.NotifyAsync(NotificationRecipients.Employees(document.EmployeeId.Value),
                request.Verify ? NotificationTexts.DocumentVerified(document.Title) : NotificationTexts.DocumentRejected(document.Title, request.Reason!),
                cancellationToken);
        }
        return await SavedAsync(document, actor, request.Verify ? DocumentMessages.Verified : DocumentMessages.Rejected, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        var (document, actor) = await LoadAsync(request.Id, cancellationToken);
        if (document == null) return ApiResponse<bool>.Fail(DocumentMessages.NotFound);
        if (!actor.Actions(document).Delete) return ApiResponse<bool>.Fail(DocumentMessages.ActionNotAllowed);

        document.Delete(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, DocumentMessages.Deleted);
    }
}
