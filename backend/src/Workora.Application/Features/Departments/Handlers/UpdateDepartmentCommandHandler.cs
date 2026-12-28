using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Departments.Commands;
using Workora.Application.Features.Departments.Common;
using Workora.Application.Features.Departments.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Handlers;

/// <summary>
/// Handler for <see cref="UpdateDepartmentCommand"/>.
/// </summary>
public class UpdateDepartmentCommandHandler : IRequestHandler<UpdateDepartmentCommand, ApiResponse<DepartmentDto>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IEntityIdResolver _ids;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateDepartmentCommandHandler"/> class.
    /// </summary>
    public UpdateDepartmentCommandHandler(
        IDepartmentRepository departmentRepository,
        IEntityIdResolver ids,
        IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _ids = ids;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DepartmentDto>> Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (department == null)
        {
            return ApiResponse<DepartmentDto>.Fail(DepartmentMessages.NotFound);
        }

        var isUnique = await _departmentRepository.IsCodeUniqueAsync(department.CompanyId, request.Code, department.Id, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<DepartmentDto>.Fail(DepartmentMessages.CodeAlreadyExists);
        }

        var parentId = await _ids.RequireIdAsync<Department>(request.ParentDepartmentId, cancellationToken);
        // A head the caller may not see was sent to them as null; saving that back must not remove them.
        var headId = await _ids.RequireIdOrKeepHiddenAsync<Employee>(request.HeadEmployeeId, department.HeadEmployeeId, cancellationToken);
        department.Update(request.Code, request.Name, headId, parentId);
        _departmentRepository.Update(department);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _departmentRepository.GetWithDetailsAsync(department.Uuid, cancellationToken);
        return ApiResponse<DepartmentDto>.Success(DepartmentDto.From(saved!, await _ids.HeadUuidsAsync([saved!], cancellationToken)), DepartmentMessages.Updated);
    }
}
