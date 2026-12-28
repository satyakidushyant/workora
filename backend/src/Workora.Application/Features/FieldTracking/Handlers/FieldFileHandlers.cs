using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Handlers;

/// <summary>
/// Handler for a visit's client signature and photos (FR-27.2). Only the person on the visit adds or removes them, while the visit is
/// open or on the day of its check-out; whoever may see the visit may open them. A replaced or removed file stays in storage, as
/// documents do, in case it is needed for an audit.
/// </summary>
public class FieldFileHandlers :
    IRequestHandler<AddFieldVisitFileCommand, ApiResponse<FieldVisitDto>>,
    IRequestHandler<DeleteFieldVisitFileCommand, ApiResponse<FieldVisitDto>>,
    IRequestHandler<GetFieldVisitFileQuery, ApiResponse<FieldVisitFileContent>>
{
    private readonly IFieldVisitRepository _visits;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IFieldActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly IFileStorageService _storage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public FieldFileHandlers(IFieldVisitRepository visits, ISelfServiceEmployeeResolver self, IFieldActorResolver actors, ITenantContext tenant,
        IFileStorageService storage, IUnitOfWork unitOfWork, IDateTimeProvider clock, IEntityIdResolver ids)
    {
        _ids = ids;
        _visits = visits;
        _self = self;
        _actors = actors;
        _tenant = tenant;
        _storage = storage;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>The signed-in employee's visit when its files may still change, or why not.</summary>
    private async Task<(FieldVisit? Visit, string? Error)> OwnChangeableVisitAsync(Guid visitId, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null) return (null, error);
        var visit = await _visits.GetDetailAsync(await _ids.IdOrNoMatchAsync<FieldVisit>(visitId, cancellationToken), cancellationToken);
        if (visit == null) return (null, FieldTrackingMessages.VisitNotFound);
        if (visit.EmployeeId != employee.Id) return (null, FieldTrackingMessages.NotYourVisitFiles);
        if (!FieldFileRules.CanChange(visit, _clock.UtcNow)) return (null, FieldTrackingMessages.FilesClosed);
        return (visit, null);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldVisitDto>> Handle(AddFieldVisitFileCommand request, CancellationToken cancellationToken)
    {
        var (visit, error) = await OwnChangeableVisitAsync(request.VisitId, cancellationToken);
        if (visit == null) return ApiResponse<FieldVisitDto>.Fail(error!);
        if (request.Kind == FieldVisitFileKind.Photo && visit.PhotoCount >= FieldLimits.MaxPhotos)
            return ApiResponse<FieldVisitDto>.Fail(FieldTrackingMessages.PhotosFull);

        // The type comes from the bytes, not the name or the browser's word for it.
        using var buffer = new MemoryStream();
        await request.File!.Content.CopyToAsync(buffer, cancellationToken);
        var contentType = FieldFileRules.Sniff(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, FieldFileRules.HeaderBytes)));
        if (!FieldFileRules.Allowed(request.Kind, contentType))
            return ApiResponse<FieldVisitDto>.Fail(request.Kind == FieldVisitFileKind.Signature ? FieldTrackingMessages.SignatureNotPng : FieldTrackingMessages.PhotoNotImage);

        buffer.Position = 0;
        var name = (request.Kind == FieldVisitFileKind.Signature ? "signature" : "photo") + Path.GetExtension(request.File.FileName).ToLowerInvariant();
        var key = await _storage.UploadAsync(buffer, name, FieldLimits.StorageModule, cancellationToken);
        try
        {
            visit.AddFile(request.Kind, key, contentType!, buffer.Length, request.SignedBy, request.Latitude, request.Longitude, _clock.UtcNow);
        }
        catch (DomainException e)
        {
            await _storage.DeleteAsync(key, cancellationToken);
            return ApiResponse<FieldVisitDto>.Fail(e.Message);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<FieldVisitDto>.Success(FieldVisitDto.From(visit),
            request.Kind == FieldVisitFileKind.Signature ? FieldTrackingMessages.SignatureSaved : FieldTrackingMessages.PhotoAdded);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldVisitDto>> Handle(DeleteFieldVisitFileCommand request, CancellationToken cancellationToken)
    {
        var (visit, error) = await OwnChangeableVisitAsync(request.VisitId, cancellationToken);
        if (visit == null) return ApiResponse<FieldVisitDto>.Fail(error!);
        var file = visit.Files.FirstOrDefault(f => f.Uuid == request.FileId);
        if (file == null) return ApiResponse<FieldVisitDto>.Fail(FieldTrackingMessages.FileNotFound);

        visit.RemoveFile(file);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<FieldVisitDto>.Success(FieldVisitDto.From(visit), FieldTrackingMessages.FileRemoved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<FieldVisitFileContent>> Handle(GetFieldVisitFileQuery request, CancellationToken cancellationToken)
    {
        // MT-P-03: like document files, these are not opened in support mode without superadmin.tenant.sensitive.
        if (!_tenant.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted, FieldTrackingMessages.FilesNotAvailableInSupport);
        }

        var actor = await _actors.ResolveAsync(cancellationToken);
        var visit = await _visits.GetDetailAsync(await _ids.IdOrNoMatchAsync<FieldVisit>(request.VisitId, cancellationToken), cancellationToken);
        if (visit == null || !actor.CanSee(visit.Employee)) return ApiResponse<FieldVisitFileContent>.Fail(FieldTrackingMessages.VisitNotFound);
        var file = visit.Files.FirstOrDefault(f => f.Uuid == request.FileId);
        if (file == null) return ApiResponse<FieldVisitFileContent>.Fail(FieldTrackingMessages.FileNotFound);

        var stream = await _storage.OpenReadAsync(file.FileKey, cancellationToken);
        return stream == null
            ? ApiResponse<FieldVisitFileContent>.Fail(FieldTrackingMessages.FileNotFound)
            : ApiResponse<FieldVisitFileContent>.Success(new FieldVisitFileContent(stream, FieldFileRules.FileName(visit, file), file.ContentType));
    }
}
