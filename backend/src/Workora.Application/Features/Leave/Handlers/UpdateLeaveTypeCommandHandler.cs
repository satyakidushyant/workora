using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="UpdateLeaveTypeCommand"/>.
/// </summary>
public class UpdateLeaveTypeCommandHandler : IRequestHandler<UpdateLeaveTypeCommand, ApiResponse<LeaveTypeDto>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateLeaveTypeCommandHandler"/> class.
    /// </summary>
    public UpdateLeaveTypeCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _leaveRequestRepository = leaveRequestRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveTypeDto>> Handle(UpdateLeaveTypeCommand request, CancellationToken cancellationToken)
    {
        var leaveType = await _leaveRequestRepository.GetLeaveTypeByIdAsync(await _ids.IdOrNoMatchAsync<LeaveType>(request.Id, cancellationToken), cancellationToken);
        if (leaveType == null)
        {
            return ApiResponse<LeaveTypeDto>.Fail(LeaveMessages.TypeNotFound);
        }

        if (await _leaveRequestRepository.IsLeaveTypeCodeTakenAsync(leaveType.CompanyId, request.Code, leaveType.Id, cancellationToken))
        {
            const string codeTaken = "Another leave type already uses this code.";
            return ApiResponse<LeaveTypeDto>.Fail(codeTaken, [new FieldError("Code", codeTaken)]);
        }

        leaveType.IsActive = request.IsActive;
        leaveType.Update(
            request.Name.Trim(),
            request.Code.Trim(),
            request.AnnualQuota,
            request.RequiresHrApproval,
            request.AllowNegativeBalance,
            request.Description);
        if (request.IsPaid.HasValue)
        {
            leaveType.SetPaid(request.IsPaid.Value);
        }

        leaveType.SetAccrualPolicy(request.AccrualMethod ?? leaveType.AccrualMethod, request.CarryForwardLimit ?? leaveType.CarryForwardLimit);

        leaveType.SetEncashmentPolicy(request.IsEncashable ?? leaveType.IsEncashable,
            request.EncashMaxDaysPerYear ?? leaveType.EncashMaxDaysPerYear, request.EncashMinBalance ?? leaveType.EncashMinBalance);

        _leaveRequestRepository.UpdateLeaveType(leaveType);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<LeaveTypeDto>(leaveType);
        await LeaveTypeCompanyUuids.FillAsync(_ids, [leaveType], [dto], cancellationToken);
        return ApiResponse<LeaveTypeDto>.Success(dto, LeaveMessages.TypeUpdated);
    }
}
