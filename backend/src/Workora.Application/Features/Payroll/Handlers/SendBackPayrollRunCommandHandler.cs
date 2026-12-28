using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>Handler for <see cref="SendBackPayrollRunCommand"/>.</summary>
public sealed class SendBackPayrollRunCommandHandler : IRequestHandler<SendBackPayrollRunCommand, ApiResponse<PayrollRunApprovalsDto>>
{
    private readonly IPayrollRepository _runs;
    private readonly IPayrollApprovalRepository _approvals;
    private readonly IPayrollApprovalLoader _loader;
    private readonly INotifier _notifier;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the <see cref="SendBackPayrollRunCommandHandler"/> class.</summary>
    public SendBackPayrollRunCommandHandler(IPayrollRepository runs, IPayrollApprovalRepository approvals, IPayrollApprovalLoader loader, INotifier notifier,
        IDateTimeProvider clock, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _runs = runs;
        _approvals = approvals;
        _loader = loader;
        _notifier = notifier;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunApprovalsDto>> Handle(SendBackPayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _runs.GetByIdAsync(await _ids.IdOrNoMatchAsync<PayrollRun>(request.Id, cancellationToken), cancellationToken);
        if (run == null) return ApiResponse<PayrollRunApprovalsDto>.Fail(PayrollMessages.RunNotFound);
        if (run.Status != PayrollStatus.Calculated) return ApiResponse<PayrollRunApprovalsDto>.Fail(PayrollApprovalMessages.OnlyCalculated);

        var levels = await _approvals.LevelsAsync(run.CompanyId, cancellationToken);
        if (levels.Count == 0) return ApiResponse<PayrollRunApprovalsDto>.Fail(PayrollApprovalMessages.NoChain);

        var me = await _loader.CurrentUserAsync(cancellationToken);
        if (!PayrollApprovalChain.CanSendBack(levels, me.RoleIds)) return ApiResponse<PayrollRunApprovalsDto>.Fail(PayrollApprovalMessages.NotAnApprover);

        var signatures = PayrollApprovalChain.Signatures(levels, await _approvals.HistoryAsync(run.Id, cancellationToken), run.ApprovalRound);
        var waiting = PayrollApprovalChain.Next(levels, signatures) ?? levels[^1];
        var reason = request.Reason.Trim();
        await _approvals.AddAsync(PayrollRunApproval.SentBack(run, waiting, me.Id, _clock.UtcNow, reason), cancellationToken);
        run.SendBack();
        _runs.Update(run);

        await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Payroll.Manage, run.CompanyId),
            new NotificationContent(PayrollApprovalMessages.SentBackTitle,
                string.Format(PayrollApprovalMessages.SentBackFormat, PayrollApprovalView.MonthName(run), me.Name, reason),
                NotificationType.Warning, PayrollApprovalNotices.RunUrl(run)), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<PayrollRunApprovalsDto>.Success(await _loader.ViewAsync(run, cancellationToken), PayrollApprovalMessages.SentBack);
    }
}
