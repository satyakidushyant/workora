using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="UpdateEmployeeCommand"/>.
/// </summary>
public class UpdateEmployeeCommandHandler : IRequestHandler<UpdateEmployeeCommand, ApiResponse<EmployeeDto>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateEmployeeCommandHandler"/> class.
    /// </summary>
    public UpdateEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeDto>> Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByUuidAsync(request.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.NotFound);
        }

        var managerId = await _ids.RequireIdOrKeepHiddenAsync<Employee>(request.ManagerId, employee.ManagerId, cancellationToken);
        if (managerId == employee.Id)
        {
            return ApiResponse<EmployeeDto>.Fail(EmployeeMessages.CannotBeOwnManager);
        }

        employee.UpdateProfile(
            request.FirstName,
            request.LastName,
            request.Phone,
            request.DateOfBirth,
            request.Gender,
            request.MaritalStatus,
            managerId,
            request.Address);

        _employeeRepository.Update(employee);
        _unitOfWork.ExpectVersion(employee, request.Version);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var fullyLoaded = await _employeeRepository.GetWithFullDetailsAsync(employee.Id, cancellationToken);
        var saved = fullyLoaded ?? employee;
        var dto = await _mapper.Map<EmployeeDto>(saved).WithUuidsAsync(saved, _ids, cancellationToken);
        return ApiResponse<EmployeeDto>.Success(dto, EmployeeMessages.Updated);
    }
}
