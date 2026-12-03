using AutoMapper;
using MediatR;
using Workora.Application.Features.Departments.DTOs;
using Workora.Application.Features.Departments.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Handlers;

/// <summary>
/// Handler for <see cref="GetDepartmentByIdQuery"/>.
/// </summary>
public class GetDepartmentByIdQueryHandler : IRequestHandler<GetDepartmentByIdQuery, ApiResponse<DepartmentDetailDto>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDepartmentByIdQueryHandler"/> class.
    /// </summary>
    public GetDepartmentByIdQueryHandler(IDepartmentRepository departmentRepository, IMapper mapper)
    {
        _departmentRepository = departmentRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DepartmentDetailDto>> Handle(GetDepartmentByIdQuery request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (department == null)
        {
            return ApiResponse<DepartmentDetailDto>.Fail(DepartmentMessages.NotFound);
        }

        var dto = _mapper.Map<DepartmentDetailDto>(department);
        return ApiResponse<DepartmentDetailDto>.Success(dto);
    }
}
