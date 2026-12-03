using AutoMapper;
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
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignDepartmentHeadCommandHandler"/> class.
    /// </summary>
    public AssignDepartmentHeadCommandHandler(
        IDepartmentRepository departmentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DepartmentDto>> Handle(AssignDepartmentHeadCommand request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetByIdAsync(request.Id, cancellationToken);
        if (department == null)
        {
            return ApiResponse<DepartmentDto>.Fail(DepartmentMessages.NotFound);
        }

        department.AssignHead(request.HeadEmployeeId);
        _departmentRepository.Update(department);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<DepartmentDto>(department);
        return ApiResponse<DepartmentDto>.Success(dto, DepartmentMessages.Updated);
    }
}
