using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handles <see cref="RunLeaveAccrualCommand"/> for the active company.
/// </summary>
public sealed class RunLeaveAccrualCommandHandler : IRequestHandler<RunLeaveAccrualCommand, ApiResponse<LeaveAccrualResultDto>>
{
    private readonly ILeaveAccrualProcessor _processor;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="RunLeaveAccrualCommandHandler"/> class.
    /// </summary>
    public RunLeaveAccrualCommandHandler(ILeaveAccrualProcessor processor, ITenantContext tenant, IDateTimeProvider clock)
    {
        _processor = processor;
        _tenant = tenant;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveAccrualResultDto>> Handle(RunLeaveAccrualCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        if (companyId is null)
        {
            return ApiResponse<LeaveAccrualResultDto>.Fail(LeaveMessages.ValidCompanyIDIsRequired);
        }

        var result = await _processor.RunAsync(companyId.Value, DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime), cancellationToken);
        return ApiResponse<LeaveAccrualResultDto>.Success(result, LeaveMessages.LeaveAccrualRun);
    }
}
