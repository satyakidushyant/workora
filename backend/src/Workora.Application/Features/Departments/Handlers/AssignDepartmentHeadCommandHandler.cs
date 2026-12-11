using MediatR;
using Workora.Application.Features.Departments.Commands;
using Workora.Application.Features.Departments.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Handlers;

/// <summary>
/// Handler for <see cref="AssignDepartmentHeadCommand"/>.
/// </summary>
public class AssignDepartmentHeadCommandHandler : IRequestHandler<AssignDepartmentHeadCommand, ApiResponse<DepartmentDto>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignDepartmentHeadCommandHandler"/> class.
    /// </summary>
    public AssignDepartmentHeadCommandHandler(
        IDepartmentRepository departmentRepository,
        IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DepartmentDto>> Handle(AssignDepartmentHeadCommand request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (department == null)
        {
            return ApiResponse<DepartmentDto>.Fail(DepartmentMessages.NotFound);
        }

        department.AssignHead(request.HeadEmployeeId);
        _departmentRepository.Update(department);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<DepartmentDto>.Success(DepartmentDto.From(department), DepartmentMessages.Updated);
    }
}
