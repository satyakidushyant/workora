using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="UnassignShiftCommand"/>.
/// </summary>
public class UnassignShiftCommandHandler : IRequestHandler<UnassignShiftCommand, ApiResponse<bool>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnassignShiftCommandHandler"/> class.
    /// </summary>
    public UnassignShiftCommandHandler(IShiftRepository shiftRepository, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _shiftRepository = shiftRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(UnassignShiftCommand request, CancellationToken cancellationToken)
    {
        var activeAssignment = await _shiftRepository.GetActiveAssignmentAsync(await _ids.IdOrNoMatchAsync<Employee>(request.EmployeeId, cancellationToken), request.EffectiveTo, cancellationToken);
        if (activeAssignment == null)
        {
            return ApiResponse<bool>.Fail(ShiftMessages.NoActiveAssignment);
        }

        activeAssignment.EndAssignment(request.EffectiveTo);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ShiftMessages.Unassigned);
    }
}
