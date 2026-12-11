using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Designations.Commands;
using Workora.Application.Features.Designations.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Designations.Handlers;

/// <summary>
/// Handler for <see cref="UpdateDesignationCommand"/>.
/// </summary>
public class UpdateDesignationCommandHandler : IRequestHandler<UpdateDesignationCommand, ApiResponse<DesignationDto>>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly IEntityIdResolver _ids;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateDesignationCommandHandler"/> class.
    /// </summary>
    public UpdateDesignationCommandHandler(
        IDesignationRepository designationRepository,
        IEntityIdResolver ids,
        IUnitOfWork unitOfWork)
    {
        _designationRepository = designationRepository;
        _ids = ids;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DesignationDto>> Handle(UpdateDesignationCommand request, CancellationToken cancellationToken)
    {
        var designation = await _designationRepository.GetDetailAsync(request.Id, cancellationToken);
        if (designation == null)
        {
            return ApiResponse<DesignationDto>.Fail(DesignationMessages.NotFound);
        }

        var departmentId = await _ids.RequireIdAsync<Department>(request.DepartmentId, cancellationToken);
        var isUnique = await _designationRepository.IsTitleUniqueAsync(departmentId, request.Title, designation.Id, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<DesignationDto>.Fail(DesignationMessages.TitleAlreadyExists);
        }

        designation.Update(departmentId, request.Title, request.Level, request.Grade, request.Description);
        _designationRepository.Update(designation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _designationRepository.GetDetailAsync(designation.Uuid, cancellationToken);
        return ApiResponse<DesignationDto>.Success(DesignationDto.From(saved!), DesignationMessages.Updated);
    }
}
