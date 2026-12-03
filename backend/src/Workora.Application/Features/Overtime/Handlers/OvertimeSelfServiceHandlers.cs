using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Overtime.Commands;
using Workora.Application.Features.Overtime.Common;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Handlers;

/// <summary>Handler for the employee's own overtime commands.</summary>
public class OvertimeSelfServiceHandlers :
    IRequestHandler<CreateOvertimeCommand, ApiResponse<OvertimeRequestDto>>,
    IRequestHandler<CancelOvertimeCommand, ApiResponse<OvertimeRequestDto>>
{
    private readonly IOvertimeRequestRepository _requests;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OvertimeSelfServiceHandlers(IOvertimeRequestRepository requests, ISelfServiceEmployeeResolver self, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _requests = requests;
        _self = self;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRequestDto>> Handle(CreateOvertimeCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(error!.Value.GetDescription());
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);
        string? dateProblem = null;
        if (request.OvertimeDate < today.AddDays(-OvertimeLimits.MaxDaysBack))
            dateProblem = $"Ask within {OvertimeLimits.MaxDaysBack} days of the overtime.";
        else if (request.OvertimeDate > today.AddDays(OvertimeLimits.MaxDaysAhead))
            dateProblem = $"Overtime can be planned at most {OvertimeLimits.MaxDaysAhead} days ahead.";
        else if (request.OvertimeDate < employee.HireDate)
            dateProblem = "That is before you joined.";
        else if (employee.TerminationDate.HasValue && request.OvertimeDate > employee.TerminationDate.Value)
            dateProblem = "That is after your last working day.";
        if (dateProblem != null)
        {
            return ApiResponse<OvertimeRequestDto>.Fail("Check the date.", new List<FieldError> { new("overtimeDate", dateProblem) });
        }

        if (await _requests.HasOpenRequestOnAsync(employee.Id, request.OvertimeDate, cancellationToken))
        {
            return ApiResponse<OvertimeRequestDto>.Fail(ResponseMessage.OvertimeRequestAlreadyExists.GetDescription(),
                new List<FieldError> { new("overtimeDate", "You already have overtime on this day.") });
        }

        var overtime = OvertimeRequest.Create(employee.CompanyId, employee.Id, request.OvertimeDate, request.StartTime, request.EndTime, request.Reason);
        await _requests.AddAsync(overtime, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _requests.GetWithEmployeeAsync(overtime.Id, cancellationToken);
        return ApiResponse<OvertimeRequestDto>.Success(OvertimeRequestDto.From(saved!, null, own: true),
            ResponseMessage.OvertimeRequestCreated.GetDescription());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRequestDto>> Handle(CancelOvertimeCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(error!.Value.GetDescription());
        }

        var overtime = await _requests.GetWithEmployeeAsync(request.Id, cancellationToken);
        if (overtime == null || overtime.EmployeeId != employee.Id)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(ResponseMessage.OvertimeRequestNotFound.GetDescription());
        }

        if (!overtime.IsPending)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(overtime.Status == OvertimeRequestStatus.Approved
                ? ResponseMessage.OvertimeApprovedCannotCancel.GetDescription()
                : ResponseMessage.OvertimeRequestAlreadyClosed.GetDescription());
        }

        overtime.Cancel();
        _requests.Update(overtime);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<OvertimeRequestDto>.Success(OvertimeRequestDto.From(overtime, null, own: true),
            ResponseMessage.OvertimeRequestCancelled.GetDescription());
    }
}
