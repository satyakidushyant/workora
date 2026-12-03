using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="UpdateShiftCommand"/>.
/// </summary>
public class UpdateShiftCommandHandler : IRequestHandler<UpdateShiftCommand, ApiResponse<ShiftDto>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateShiftCommandHandler"/> class.
    /// </summary>
    public UpdateShiftCommandHandler(
        IShiftRepository shiftRepository,
        IBranchRepository branchRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _shiftRepository = shiftRepository;
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftDto>> Handle(UpdateShiftCommand request, CancellationToken cancellationToken)
    {
        var shift = await _shiftRepository.GetByIdAsync(request.Id, cancellationToken);
        if (shift == null)
        {
            return ApiResponse<ShiftDto>.Fail(ResponseMessage.ShiftNotFound.GetDescription());
        }

        if (request.BranchId.HasValue)
        {
            var branch = await _branchRepository.GetByIdAsync(request.BranchId.Value, cancellationToken);
            if (branch == null || branch.CompanyId != shift.CompanyId)
            {
                return ApiResponse<ShiftDto>.Fail("Choose a branch of this company.");
            }
        }

        var isUnique = await _shiftRepository.IsCodeUniqueAsync(shift.CompanyId, request.Code, request.Id, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<ShiftDto>.Fail(ResponseMessage.ShiftCodeAlreadyExists.GetDescription());
        }

        shift.Update(
            request.Name,
            request.Code,
            request.StartTime,
            request.EndTime,
            request.SpansMidnight,
            request.GracePeriodMinutes,
            request.BreakMinutes,
            request.BranchId,
            request.Description);

        _shiftRepository.Update(shift);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<ShiftDto>(shift);
        return ApiResponse<ShiftDto>.Success(dto, ResponseMessage.ShiftUpdated.GetDescription());
    }
}
