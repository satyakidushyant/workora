using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.QrPoints.Commands;
using Workora.Application.Features.QrPoints.Common;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Handlers;

/// <summary>Adding and managing the active company's QR points and their display links (FR-17.6).</summary>
public class QrPointCommandHandlers :
    IRequestHandler<CreateQrPointCommand, ApiResponse<IssuedQrPointKeyDto>>,
    IRequestHandler<UpdateQrPointCommand, ApiResponse<QrPointDto>>,
    IRequestHandler<RenewQrPointLinkCommand, ApiResponse<IssuedQrPointKeyDto>>,
    IRequestHandler<SetQrPointActiveCommand, ApiResponse<QrPointDto>>
{
    private readonly IQrPointRepository _points;
    private readonly IGenericRepository<Branch> _branches;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="QrPointCommandHandlers"/> class.</summary>
    public QrPointCommandHandlers(IQrPointRepository points, IGenericRepository<Branch> branches, ITenantContext tenant, IUnitOfWork unitOfWork,
        IDateTimeProvider clock)
    {
        _points = points;
        _branches = branches;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private static ApiResponse<T> FieldFail<T>(string field, string message) => ApiResponse<T>.Fail(message, [new FieldError(field, message)]);

    /// <inheritdoc />
    public async Task<ApiResponse<IssuedQrPointKeyDto>> Handle(CreateQrPointCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<IssuedQrPointKeyDto>.Fail(QrPointMessages.NoCompany);
        if (await _points.CountAsync(companyId, cancellationToken) >= QrPointLimits.MaxPointsPerCompany)
        {
            return ApiResponse<IssuedQrPointKeyDto>.Fail(string.Format(QrPointMessages.TooManyPointsFormat, QrPointLimits.MaxPointsPerCompany));
        }

        var name = request.Name.Trim();
        if (await _points.NameTakenAsync(companyId, name, null, cancellationToken))
        {
            return FieldFail<IssuedQrPointKeyDto>(nameof(request.Name), QrPointMessages.NameTaken);
        }

        var (branchOk, branchId) = await BranchAsync(request.BranchId, companyId, cancellationToken);
        if (!branchOk)
        {
            return FieldFail<IssuedQrPointKeyDto>(nameof(request.BranchId), QrPointMessages.BranchNotFound);
        }

        var (key, prefix, hash) = QrPointKeys.Issue();
        var point = QrPoint.Create(companyId, branchId, name, prefix, hash, _clock.UtcNow);
        await _points.AddAsync(point, cancellationToken);
        var saved = await SavedAsync(point, cancellationToken);
        return ApiResponse<IssuedQrPointKeyDto>.Success(new IssuedQrPointKeyDto(saved, key), QrPointMessages.Created);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<QrPointDto>> Handle(UpdateQrPointCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<QrPointDto>.Fail(QrPointMessages.NoCompany);
        var point = await _points.GetForUpdateAsync(request.Uuid, companyId, cancellationToken);
        if (point == null) return ApiResponse<QrPointDto>.Fail(QrPointMessages.NotFound);

        var name = request.Name.Trim();
        if (await _points.NameTakenAsync(companyId, name, point.Id, cancellationToken))
        {
            return FieldFail<QrPointDto>(nameof(request.Name), QrPointMessages.NameTaken);
        }

        var (branchOk, branchId) = await BranchAsync(request.BranchId, companyId, cancellationToken);
        if (!branchOk)
        {
            return FieldFail<QrPointDto>(nameof(request.BranchId), QrPointMessages.BranchNotFound);
        }

        point.Update(branchId, name);
        return ApiResponse<QrPointDto>.Success(await SavedAsync(point, cancellationToken), QrPointMessages.Updated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IssuedQrPointKeyDto>> Handle(RenewQrPointLinkCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<IssuedQrPointKeyDto>.Fail(QrPointMessages.NoCompany);
        var point = await _points.GetForUpdateAsync(request.Uuid, companyId, cancellationToken);
        if (point == null) return ApiResponse<IssuedQrPointKeyDto>.Fail(QrPointMessages.NotFound);

        var (key, prefix, hash) = QrPointKeys.Issue();
        point.RenewLink(prefix, hash, _clock.UtcNow);
        var saved = await SavedAsync(point, cancellationToken);
        return ApiResponse<IssuedQrPointKeyDto>.Success(new IssuedQrPointKeyDto(saved, key), QrPointMessages.LinkRenewed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<QrPointDto>> Handle(SetQrPointActiveCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<QrPointDto>.Fail(QrPointMessages.NoCompany);
        var point = await _points.GetForUpdateAsync(request.Uuid, companyId, cancellationToken);
        if (point == null) return ApiResponse<QrPointDto>.Fail(QrPointMessages.NotFound);

        point.SetActive(request.Active);
        return ApiResponse<QrPointDto>.Success(await SavedAsync(point, cancellationToken),
            request.Active ? QrPointMessages.Activated : QrPointMessages.Deactivated);
    }

    // Saves once, then reloads the point with its branch and latest scan.
    private async Task<QrPointDto> SavedAsync(QrPoint point, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _points.GetWithBranchAsync(point.Uuid, cancellationToken) ?? point;
        var used = await _points.LastUsedAsync(new[] { saved.Id }, cancellationToken);
        return QrPointDto.From(saved, used.TryGetValue(saved.Id, out var at) ? at : null);
    }

    // The branch's internal id when it is one of the company's (null for every branch); Ok is false otherwise.
    private async Task<(bool Ok, int? BranchId)> BranchAsync(Guid? branchUuid, int companyId, CancellationToken cancellationToken)
    {
        if (branchUuid is not Guid uuid) return (true, null);
        var branch = await _branches.GetFirstOrDefaultAsync(b => b.Uuid == uuid, cancellationToken);
        return branch != null && branch.CompanyId == companyId ? (true, branch.Id) : (false, null);
    }
}
