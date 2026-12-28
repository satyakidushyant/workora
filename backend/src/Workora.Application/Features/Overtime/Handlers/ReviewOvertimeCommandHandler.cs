using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common;
using Workora.Application.Features.Overtime.Commands;
using Workora.Application.Features.Overtime.Common;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Handlers;

/// <summary>Handler for <see cref="ReviewOvertimeCommand"/>.</summary>
public class ReviewOvertimeCommandHandler : IRequestHandler<ReviewOvertimeCommand, ApiResponse<OvertimeRequestDto>>
{
    private readonly IOvertimeRequestRepository _requests;
    private readonly IOvertimeReviewerResolver _reviewers;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReviewOvertimeCommandHandler(IOvertimeRequestRepository requests, IOvertimeReviewerResolver reviewers, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _requests = requests;
        _reviewers = reviewers;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRequestDto>> Handle(ReviewOvertimeCommand request, CancellationToken cancellationToken)
    {
        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        var overtime = await _requests.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<OvertimeRequest>(request.Id, cancellationToken), cancellationToken);
        if (overtime == null || !reviewer.CanSee(overtime))
        {
            return ApiResponse<OvertimeRequestDto>.Fail(OvertimeMessages.RequestNotFound);
        }

        if (overtime.EmployeeId == reviewer.EmployeeId)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(CommonMessages.CannotReviewOwnRequest);
        }

        if (!overtime.IsPending)
        {
            return ApiResponse<OvertimeRequestDto>.Fail((request.Approve
                ? OvertimeMessages.OnlyPendingCanBeApproved : OvertimeMessages.OnlyPendingCanBeRejected));
        }

        if (!reviewer.CanReview(overtime))
        {
            return ApiResponse<OvertimeRequestDto>.Fail(OvertimeMessages.RequestNotFound);
        }

        var userId = await _self.CurrentUserIdAsync(cancellationToken);
        if (request.Approve)
            overtime.Approve(userId, request.Comments);
        else
            overtime.Reject(userId, request.Comments!);

        _requests.Update(overtime);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<OvertimeRequestDto>.Success(await OvertimeRequestDto.FromAsync(overtime, reviewer, _ids, cancellationToken),
            (request.Approve ? OvertimeMessages.RequestApproved : OvertimeMessages.RequestRejected));
    }
}
