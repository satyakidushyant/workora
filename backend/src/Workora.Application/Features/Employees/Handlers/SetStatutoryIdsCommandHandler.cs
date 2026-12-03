using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Employees.Commands;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="SetStatutoryIdsCommand"/>.
/// </summary>
public class SetStatutoryIdsCommandHandler : IRequestHandler<SetStatutoryIdsCommand, ApiResponse<bool>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public SetStatutoryIdsCommandHandler(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(SetStatutoryIdsCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
        }

        var pan = SetStatutoryIdsCommand.Normalize(request.Pan);
        var uan = SetStatutoryIdsCommand.Normalize(request.Uan);
        var esic = SetStatutoryIdsCommand.Normalize(request.EsicNumber);

        var clashes = await _employeeRepository.GetStatutoryIdClashesAsync(employee.Id, pan, uan, esic, cancellationToken);
        var errors = new List<FieldError>();
        if (clashes.Pan) errors.Add(new FieldError("pan", ResponseMessage.PanAlreadyUsed.GetDescription()));
        if (clashes.Uan) errors.Add(new FieldError("uan", ResponseMessage.UanAlreadyUsed.GetDescription()));
        if (clashes.EsicNumber) errors.Add(new FieldError("esicNumber", ResponseMessage.EsicNumberAlreadyUsed.GetDescription()));
        if (errors.Count > 0)
        {
            return ApiResponse<bool>.Fail(errors[0].Message, errors);
        }

        employee.SetStatutoryIds(pan, uan, esic);
        _employeeRepository.Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, ResponseMessage.StatutoryIdsUpdated.GetDescription());
    }
}
