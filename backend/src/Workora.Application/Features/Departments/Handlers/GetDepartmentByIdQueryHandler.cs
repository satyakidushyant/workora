using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Departments.Common;
using Workora.Application.Features.Departments.DTOs;
using Workora.Application.Features.Departments.Queries;
using Workora.Domain.Entities;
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
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDepartmentByIdQueryHandler"/> class.
    /// </summary>
    public GetDepartmentByIdQueryHandler(IDepartmentRepository departmentRepository, IEntityIdResolver ids)
    {
        _ids = ids;
        _departmentRepository = departmentRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DepartmentDetailDto>> Handle(GetDepartmentByIdQuery request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (department == null)
        {
            return ApiResponse<DepartmentDetailDto>.Fail(DepartmentMessages.NotFound);
        }

        return ApiResponse<DepartmentDetailDto>.Success(DepartmentDetailDto.From(department, await _ids.HeadUuidsAsync([department], cancellationToken)));
    }
}
