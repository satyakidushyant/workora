using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Commands;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

/// <summary>
/// Handler for tax-declaration proofs (FR-29.5). The employee uploads and takes back their own proofs while proof checking is open;
/// Finance (compliance.manage) verifies or rejects each one, never their own, and closes proof checking, after which tax follows the
/// verified proofs. A removed proof's file stays in storage, as document files do.
/// </summary>
public class TaxProofHandlers :
    IRequestHandler<AddMyTaxProofCommand, ApiResponse<TaxDeclarationDto>>,
    IRequestHandler<DeleteMyTaxProofCommand, ApiResponse<TaxDeclarationDto>>,
    IRequestHandler<ReviewTaxProofCommand, ApiResponse<TaxDeclarationDto>>,
    IRequestHandler<SetTaxProofsClosedCommand, ApiResponse<TaxDeclarationDto>>,
    IRequestHandler<GetTaxProofFileQuery, ApiResponse<TaxProofFile>>,
    IRequestHandler<GetMyTaxProofFileQuery, ApiResponse<TaxProofFile>>
{
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IFileStorageService _storage;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TaxProofHandlers(ITaxDeclarationRepository declarations, ISelfServiceEmployeeResolver self, ITenantContext tenant,
        IFileStorageService storage, INotifier notifier, IUnitOfWork unitOfWork, IDateTimeProvider clock, IEntityIdResolver ids)
    {
        _ids = ids;
        _declarations = declarations;
        _self = self;
        _tenant = tenant;
        _storage = storage;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxDeclarationDto>> Handle(AddMyTaxProofCommand request, CancellationToken cancellationToken)
    {
        var current = TaxYear.Current(_clock.UtcNow);
        if (request.FinancialYearStart < current || request.FinancialYearStart > current + 1)
            return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxProofYearClosed);

        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null) return ApiResponse<TaxDeclarationDto>.Fail(error!);
        var declaration = await _declarations.GetForEmployeeAsync(employee.Id, request.FinancialYearStart, cancellationToken);
        if (declaration == null) return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxProofNoDeclaration);

        // The type comes from the bytes, not the name or the browser's word for it.
        using var buffer = new MemoryStream();
        await request.File!.Content.CopyToAsync(buffer, cancellationToken);
        var contentType = TaxProofRules.Sniff(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, TaxProofRules.HeaderBytes)));
        if (contentType == null) return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxProofFileType);

        buffer.Position = 0;
        var fileName = Path.GetFileName(request.File.FileName);
        if (fileName.Length > TaxDeclarationLimits.ProofFileNameMaxLength)
            fileName = fileName[..(TaxDeclarationLimits.ProofFileNameMaxLength - 10)] + Path.GetExtension(fileName);
        var key = await _storage.UploadAsync(buffer, "proof" + Path.GetExtension(fileName).ToLowerInvariant(), TaxDeclarationLimits.ProofStorageModule,
            cancellationToken);
        try
        {
            declaration.AddProof(request.Section, request.Amount, request.Description, key, fileName, contentType, buffer.Length, _clock.UtcNow);
        }
        catch (DomainException e)
        {
            await _storage.DeleteAsync(key, cancellationToken);
            return ApiResponse<TaxDeclarationDto>.Fail(e.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<TaxDeclarationDto>.Success(TaxDeclarationMapper.ToDto(declaration), ComplianceMessages.TaxProofAdded);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxDeclarationDto>> Handle(DeleteMyTaxProofCommand request, CancellationToken cancellationToken)
    {
        var (declaration, proof, error) = await OwnProofAsync(request.ProofId, cancellationToken);
        if (proof == null) return ApiResponse<TaxDeclarationDto>.Fail(error!);
        try
        {
            declaration!.RemoveProof(proof);
        }
        catch (DomainException e)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(e.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<TaxDeclarationDto>.Success(TaxDeclarationMapper.ToDto(declaration), ComplianceMessages.TaxProofRemoved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxDeclarationDto>> Handle(ReviewTaxProofCommand request, CancellationToken cancellationToken)
    {
        var declaration = await _declarations.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<TaxDeclaration>(request.DeclarationId, cancellationToken), cancellationToken);
        if (declaration == null) return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxDeclarationNotFound);
        var proof = declaration.Proofs.FirstOrDefault(p => p.Uuid == request.ProofId);
        if (proof == null) return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxProofNotFound);

        var reviewerId = await _self.CurrentUserIdAsync(cancellationToken);
        if (declaration.Employee.UserId == reviewerId) return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxProofOwnNotAllowed);
        try
        {
            declaration.ReviewProof(proof, request.Accept, reviewerId, request.Comments, _clock.UtcNow);
        }
        catch (DomainException e)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(e.Message);
        }

        if (!request.Accept)
        {
            await _notifier.NotifyAsync(NotificationRecipients.Employees(declaration.EmployeeId),
                NotificationTexts.TaxProofRejected(TaxProofRules.Name(proof.Section), proof.Amount, request.Comments!), cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<TaxDeclarationDto>.Success(TaxDeclarationMapper.ToDto(declaration),
            request.Accept ? ComplianceMessages.TaxProofVerified : ComplianceMessages.TaxProofRejected);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxDeclarationDto>> Handle(SetTaxProofsClosedCommand request, CancellationToken cancellationToken)
    {
        var declaration = await _declarations.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<TaxDeclaration>(request.DeclarationId, cancellationToken), cancellationToken);
        if (declaration == null) return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxDeclarationNotFound);

        var userId = await _self.CurrentUserIdAsync(cancellationToken);
        if (declaration.Employee.UserId == userId) return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxProofOwnNotAllowed);
        try
        {
            if (request.Close) declaration.CloseProofs(userId, _clock.UtcNow);
            else declaration.ReopenProofs();
        }
        catch (DomainException e)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(e.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<TaxDeclarationDto>.Success(TaxDeclarationMapper.ToDto(declaration),
            request.Close ? ComplianceMessages.TaxProofsClosedDone : ComplianceMessages.TaxProofsReopened);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxProofFile>> Handle(GetTaxProofFileQuery request, CancellationToken cancellationToken)
    {
        RequireSensitiveData();
        var declaration = await _declarations.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<TaxDeclaration>(request.DeclarationId, cancellationToken), cancellationToken);
        var proof = declaration?.Proofs.FirstOrDefault(p => p.Uuid == request.ProofId);
        return proof == null ? ApiResponse<TaxProofFile>.Fail(ComplianceMessages.TaxProofNotFound) : await OpenAsync(proof, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxProofFile>> Handle(GetMyTaxProofFileQuery request, CancellationToken cancellationToken)
    {
        RequireSensitiveData();
        var (_, proof, error) = await OwnProofAsync(request.ProofId, cancellationToken);
        return proof == null ? ApiResponse<TaxProofFile>.Fail(error!) : await OpenAsync(proof, cancellationToken);
    }

    /// <summary>The signed-in employee's proof with its declaration; anyone else's reads as not found.</summary>
    private async Task<(TaxDeclaration? Declaration, TaxDeclarationProof? Proof, string? Error)> OwnProofAsync(Guid proofId, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null) return (null, null, error);
        var declaration = await _declarations.GetByProofAsync(await _ids.IdOrNoMatchAsync<TaxDeclarationProof>(proofId, cancellationToken), cancellationToken);
        if (declaration == null || declaration.EmployeeId != employee.Id) return (null, null, ComplianceMessages.TaxProofNotFound);
        return (declaration, declaration.Proofs.First(p => p.Uuid == proofId), null);
    }

    private async Task<ApiResponse<TaxProofFile>> OpenAsync(TaxDeclarationProof proof, CancellationToken cancellationToken)
    {
        var stream = await _storage.OpenReadAsync(proof.FileKey, cancellationToken);
        return stream == null
            ? ApiResponse<TaxProofFile>.Fail(ComplianceMessages.TaxProofNotFound)
            : ApiResponse<TaxProofFile>.Success(new TaxProofFile(stream, TaxProofRules.DownloadName(proof), proof.ContentType));
    }

    // MT-P-03: like document files, proofs are not opened in support mode without superadmin.tenant.sensitive.
    private void RequireSensitiveData()
    {
        if (!_tenant.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted, ComplianceMessages.TaxProofsNotAvailableInSupport);
        }
    }
}
