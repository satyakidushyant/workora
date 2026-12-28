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
/// Handler for <see cref="CreateDepartmentCommand"/>.
/// </summary>
public class CreateDepartmentCommandHandler : IRequestHandler<CreateDepartmentCommand, ApiResponse<DepartmentDto>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IEntityIdResolver _ids;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateDepartmentCommandHandler"/> class.
    /// </summary>
    public CreateDepartmentCommandHandler(
        IDepartmentRepository departmentRepository,
        IEntityIdResolver ids,
        IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _ids = ids;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DepartmentDto>> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = await _ids.RequireIdAsync<Company>(request.CompanyId, cancellationToken);
        var parentId = await _ids.RequireIdAsync<Department>(request.ParentDepartmentId, cancellationToken);

        var headId = await _ids.RequireIdAsync<Employee>(request.HeadEmployeeId, cancellationToken);

        var isUnique = await _departmentRepository.IsCodeUniqueAsync(companyId, request.Code, null, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<DepartmentDto>.Fail(DepartmentMessages.CodeAlreadyExists);
        }

        var department = Department.Create(
            companyId,
            request.Code,
            request.Name,
            headId,
            parentId);

        await _departmentRepository.AddAsync(department, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _departmentRepository.GetWithDetailsAsync(department.Uuid, cancellationToken);
        return ApiResponse<DepartmentDto>.Success(DepartmentDto.From(saved!, await _ids.HeadUuidsAsync([saved!], cancellationToken)), DepartmentMessages.Created);
    }
}
