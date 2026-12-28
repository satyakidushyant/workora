using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Assets.Commands;
using Workora.Application.Features.Assets.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Handlers;

/// <summary>Handler for the asset commands.</summary>
public class AssetCommandHandlers :
    IRequestHandler<CreateAssetCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<UpdateAssetCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<AssignAssetCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<ReturnAssetCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<SendAssetToRepairCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<CompleteAssetRepairCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<RetireAssetCommand, ApiResponse<AssetDetailDto>>
{
    private readonly IAssetRepository _assets;
    private readonly IEmployeeRepository _employees;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AssetCommandHandlers(IAssetRepository assets, IEmployeeRepository employees, ISelfServiceEmployeeResolver self,
        ITenantContext tenant, IDateTimeProvider clock, IUnitOfWork unitOfWork,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _assets = assets;
        _employees = employees;
        _self = self;
        _tenant = tenant;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<AssetDetailDto> FieldFail(string field, string message) =>
        ApiResponse<AssetDetailDto>.Fail(message, new List<FieldError> { new(field, message) });

    private async Task<ApiResponse<AssetDetailDto>?> CheckFieldsAsync(AssetFields f, int companyId, int? exceptId, CancellationToken cancellationToken)
    {
        if (f.PurchaseDate.HasValue && f.PurchaseDate.Value > Today)
            return FieldFail("purchaseDate", AssetMessages.PurchaseDateCannotBeInFuture);
        if (await _assets.TagExistsAsync(companyId, f.AssetTag, exceptId, cancellationToken))
            return FieldFail("assetTag", AssetMessages.TagTaken);
        return null;
    }

    private static string NotAvailable(Asset asset) => asset.Status switch
    {
        AssetStatus.Assigned => string.Format(AssetMessages.ThisAssetIsWithTakeItFormat, AssetAssignmentDto.NameOf(asset.CurrentAssignment?.Employee)),
        AssetStatus.InRepair => AssetMessages.ThisAssetIsInRepair,
        _ => AssetMessages.ThisAssetIsRetired
    };

    // Takes the asset, not its id: a new asset only gets its id when saved.
    private async Task<ApiResponse<AssetDetailDto>> SavedAsync(Asset asset, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _assets.GetWithAssignmentsAsync(asset.Id, cancellationToken);
        return ApiResponse<AssetDetailDto>.Success(AssetDetailDto.From(saved!), message);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(CreateAssetCommand request, CancellationToken cancellationToken)
    {
        var companyId = await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);
        if (companyId is null or <= 0)
        {
            return ApiResponse<AssetDetailDto>.Fail(CompanyMessages.NotFound);
        }

        var problem = await CheckFieldsAsync(request, companyId.Value, null, cancellationToken);
        if (problem != null) return problem;

        var asset = Asset.Create(companyId.Value, request.Name, request.AssetTag, request.Category, request.SerialNumber,
            request.PurchaseCost, request.PurchaseDate, request.Notes);
        await _assets.AddAsync(asset, cancellationToken);
        return await SavedAsync(asset, AssetMessages.Created, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(UpdateAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(await _ids.IdOrNoMatchAsync<Asset>(request.Id, cancellationToken), cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(AssetMessages.NotFound);
        }

        var problem = await CheckFieldsAsync(request, asset.CompanyId, asset.Id, cancellationToken);
        if (problem != null) return problem;

        asset.Update(request.Name, request.AssetTag, request.Category, request.SerialNumber, request.PurchaseCost, request.PurchaseDate, request.Notes);
        return await SavedAsync(asset, AssetMessages.Updated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(AssignAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(await _ids.IdOrNoMatchAsync<Asset>(request.Id, cancellationToken), cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(AssetMessages.NotFound);
        }

        if (asset.Status != AssetStatus.Available)
        {
            return ApiResponse<AssetDetailDto>.Fail(NotAvailable(asset));
        }

        var employee = await _employees.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null || employee.CompanyId != asset.CompanyId)
            return FieldFail("employeeId", AssetMessages.ChooseEmployeeOfThisCompany);
        if (employee.TerminationDate.HasValue && employee.TerminationDate.Value < request.AssignedDate)
            return FieldFail("employeeId", AssetMessages.ThatEmployeeHasLeft);
        if (request.AssignedDate > Today)
            return FieldFail("assignedDate", AssetMessages.DateCannotBeInFuture);
        if (request.AssignedDate < employee.HireDate)
            return FieldFail("assignedDate", string.Format(AssetMessages.ThatIsBeforeTheyJoinedFormat, employee.HireDate));
        if (asset.LastReturnedDate is { } back && request.AssignedDate < back)
            return FieldFail("assignedDate", string.Format(AssetMessages.AssetCameBackOnPickThatFormat, back));

        asset.AssignTo(employee.Id, request.AssignedDate, request.Notes, await _self.CurrentUserIdAsync(cancellationToken));
        return await SavedAsync(asset, AssetMessages.Assigned, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(ReturnAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(await _ids.IdOrNoMatchAsync<Asset>(request.Id, cancellationToken), cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(AssetMessages.NotFound);
        }

        var current = asset.CurrentAssignment;
        if (asset.Status != AssetStatus.Assigned || current == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(AssetMessages.NotAssigned);
        }

        if (request.ReturnedDate > Today)
            return FieldFail("returnedDate", AssetMessages.DateCannotBeInFuture);
        if (request.ReturnedDate < current.AssignedDate)
            return FieldFail("returnedDate", string.Format(AssetMessages.ItWasHandedOverOnPickFormat, current.AssignedDate));

        asset.TakeBack(request.ReturnedDate, request.Condition, request.NeedsRepair, await _self.CurrentUserIdAsync(cancellationToken));
        return await SavedAsync(asset, AssetMessages.Returned, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(SendAssetToRepairCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(await _ids.IdOrNoMatchAsync<Asset>(request.Id, cancellationToken), cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(AssetMessages.NotFound);
        }

        if (asset.Status != AssetStatus.Available)
        {
            return ApiResponse<AssetDetailDto>.Fail(NotAvailable(asset));
        }

        if (request.SentDate > Today)
            return FieldFail("sentDate", AssetMessages.DateCannotBeInFuture);
        if (asset.LastReturnedDate is { } back && request.SentDate < back)
            return FieldFail("sentDate", string.Format(AssetMessages.AssetCameBackOnPickThatFormat, back));
        if (asset.LastRepairReturnedDate is { } repaired && request.SentDate < repaired)
            return FieldFail("sentDate", string.Format(AssetMessages.ItCameBackFromRepairOnPickFormat, repaired));

        asset.SendToRepair(request.SentDate, request.Issue, request.Vendor, await _self.CurrentUserIdAsync(cancellationToken));
        return await SavedAsync(asset, AssetMessages.SentToRepair, cancellationToken);
    }

    public async Task<ApiResponse<AssetDetailDto>> Handle(CompleteAssetRepairCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(await _ids.IdOrNoMatchAsync<Asset>(request.Id, cancellationToken), cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(AssetMessages.NotFound);
        }

        if (asset.Status != AssetStatus.InRepair)
        {
            return ApiResponse<AssetDetailDto>.Fail(AssetMessages.AssetIsNotInRepair);
        }

        if (request.ReturnedDate > Today)
            return FieldFail("returnedDate", AssetMessages.DateCannotBeInFuture);
        if (asset.CurrentRepair is { } repair && request.ReturnedDate < repair.SentDate)
            return FieldFail("returnedDate", string.Format(AssetMessages.ItWentForRepairOnPickFormat, repair.SentDate));

        asset.BackFromRepair(request.ReturnedDate, request.Vendor, request.Cost, request.Notes, await _self.CurrentUserIdAsync(cancellationToken));
        return await SavedAsync(asset, AssetMessages.BackFromRepair, cancellationToken);
    }

    public async Task<ApiResponse<AssetDetailDto>> Handle(RetireAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(await _ids.IdOrNoMatchAsync<Asset>(request.Id, cancellationToken), cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(AssetMessages.NotFound);
        }

        try
        {
            asset.Retire(Today, await _self.CurrentUserIdAsync(cancellationToken));
        }
        catch (DomainException e)
        {
            return ApiResponse<AssetDetailDto>.Fail(e.Message);
        }

        return await SavedAsync(asset, AssetMessages.Retired, cancellationToken);
    }
}
