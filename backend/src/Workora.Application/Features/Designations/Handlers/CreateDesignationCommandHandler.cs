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
/// Handler for <see cref="CreateDesignationCommand"/>.
/// </summary>
public class CreateDesignationCommandHandler : IRequestHandler<CreateDesignationCommand, ApiResponse<DesignationDto>>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly IEntityIdResolver _ids;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateDesignationCommandHandler"/> class.
    /// </summary>
    public CreateDesignationCommandHandler(
        IDesignationRepository designationRepository,
        IEntityIdResolver ids,
        IUnitOfWork unitOfWork)
    {
        _designationRepository = designationRepository;
        _ids = ids;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DesignationDto>> Handle(CreateDesignationCommand request, CancellationToken cancellationToken)
    {
        var departmentId = await _ids.RequireIdAsync<Department>(request.DepartmentId, cancellationToken);

        var isUnique = await _designationRepository.IsTitleUniqueAsync(departmentId, request.Title, null, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<DesignationDto>.Fail(DesignationMessages.TitleAlreadyExists);
        }

        var designation = Designation.Create(
            departmentId,
            request.Title,
            request.Level,
            request.Grade,
            request.Description);

        await _designationRepository.AddAsync(designation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _designationRepository.GetDetailAsync(designation.Uuid, cancellationToken);
        return ApiResponse<DesignationDto>.Success(DesignationDto.From(saved!), DesignationMessages.Created);
    }
}
