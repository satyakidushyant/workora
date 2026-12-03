using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Assets.Commands;
using Workora.Application.Features.Assets.Common;
using Workora.Application.Features.Assets.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Handlers;

/// <summary>Handler for the asset commands.</summary>
public class AssetCommandHandlers :
    IRequestHandler<CreateAssetCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<UpdateAssetCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<AssignAssetCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<ReturnAssetCommand, ApiResponse<AssetDetailDto>>,
    IRequestHandler<ChangeAssetStatusCommand, ApiResponse<AssetDetailDto>>
{
    private readonly IAssetRepository _assets;
    private readonly IEmployeeRepository _employees;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AssetCommandHandlers(IAssetRepository assets, IEmployeeRepository employees, ISelfServiceEmployeeResolver self,
        ITenantContext tenant, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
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
            return FieldFail("purchaseDate", "The purchase date cannot be in the future.");
        if (await _assets.TagExistsAsync(companyId, f.AssetTag, exceptId, cancellationToken))
            return FieldFail("assetTag", ResponseMessage.AssetTagTaken.GetDescription());
        return null;
    }

    // Takes the asset, not its id: a new asset only gets its id when saved.
    private async Task<ApiResponse<AssetDetailDto>> SavedAsync(Asset asset, ResponseMessage message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _assets.GetWithAssignmentsAsync(asset.Id, cancellationToken);
        return ApiResponse<AssetDetailDto>.Success(AssetDetailDto.From(saved!), message.GetDescription());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(CreateAssetCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId(request.CompanyId);
        if (companyId is null or <= 0)
        {
            return ApiResponse<AssetDetailDto>.Fail(ResponseMessage.CompanyNotFound.GetDescription());
        }

        var problem = await CheckFieldsAsync(request, companyId.Value, null, cancellationToken);
        if (problem != null) return problem;

        var asset = Asset.Create(companyId.Value, request.Name, request.AssetTag, request.Category, request.SerialNumber,
            request.PurchaseCost, request.PurchaseDate, request.Notes);
        await _assets.AddAsync(asset, cancellationToken);
        return await SavedAsync(asset, ResponseMessage.AssetCreated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(UpdateAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(request.Id, cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(ResponseMessage.AssetNotFound.GetDescription());
        }

        var problem = await CheckFieldsAsync(request, asset.CompanyId, asset.Id, cancellationToken);
        if (problem != null) return problem;

        asset.Update(request.Name, request.AssetTag, request.Category, request.SerialNumber, request.PurchaseCost, request.PurchaseDate, request.Notes);
        return await SavedAsync(asset, ResponseMessage.AssetUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(AssignAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(request.Id, cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(ResponseMessage.AssetNotFound.GetDescription());
        }

        if (asset.Status != AssetStatus.Available)
        {
            return ApiResponse<AssetDetailDto>.Fail(asset.Status switch
            {
                AssetStatus.Assigned => $"This asset is with {AssetAssignmentDto.NameOf(asset.CurrentAssignment?.Employee)}. Take it back first.",
                AssetStatus.InRepair => "This asset is in repair.",
                _ => "This asset is retired."
            });
        }

        var employee = await _employees.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee == null || employee.CompanyId != asset.CompanyId)
            return FieldFail("employeeId", "Choose an employee of this company.");
        if (employee.TerminationDate.HasValue && employee.TerminationDate.Value < request.AssignedDate)
            return FieldFail("employeeId", "That employee has left.");
        if (request.AssignedDate > Today)
            return FieldFail("assignedDate", "The date cannot be in the future.");
        if (request.AssignedDate < employee.HireDate)
            return FieldFail("assignedDate", $"That is before they joined ({employee.HireDate:dd MMM yyyy}).");
        if (asset.LastReturnedDate is { } back && request.AssignedDate < back)
            return FieldFail("assignedDate", $"The asset came back on {back:dd MMM yyyy}; pick that day or later.");

        asset.AssignTo(employee.Id, request.AssignedDate, request.Notes, await _self.CurrentUserIdAsync(cancellationToken));
        return await SavedAsync(asset, ResponseMessage.AssetAssigned, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(ReturnAssetCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(request.Id, cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(ResponseMessage.AssetNotFound.GetDescription());
        }

        var current = asset.CurrentAssignment;
        if (asset.Status != AssetStatus.Assigned || current == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(ResponseMessage.AssetNotAssigned.GetDescription());
        }

        if (request.ReturnedDate > Today)
            return FieldFail("returnedDate", "The date cannot be in the future.");
        if (request.ReturnedDate < current.AssignedDate)
            return FieldFail("returnedDate", $"It was handed over on {current.AssignedDate:dd MMM yyyy}; pick that day or later.");

        asset.TakeBack(request.ReturnedDate, request.Condition, request.NeedsRepair, await _self.CurrentUserIdAsync(cancellationToken));
        return await SavedAsync(asset, ResponseMessage.AssetReturned, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(ChangeAssetStatusCommand request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(request.Id, cancellationToken);
        if (asset == null)
        {
            return ApiResponse<AssetDetailDto>.Fail(ResponseMessage.AssetNotFound.GetDescription());
        }

        try
        {
            switch (request.Change)
            {
                case AssetStatusChange.Repair: asset.SendToRepair(); break;
                case AssetStatusChange.Repaired: asset.BackFromRepair(); break;
                default: asset.Retire(); break;
            }
        }
        catch (DomainException e)
        {
            return ApiResponse<AssetDetailDto>.Fail(e.Message);
        }

        return await SavedAsync(asset, request.Change switch
        {
            AssetStatusChange.Repair => ResponseMessage.AssetSentToRepair,
            AssetStatusChange.Repaired => ResponseMessage.AssetBackFromRepair,
            _ => ResponseMessage.AssetRetired
        }, cancellationToken);
    }
}
