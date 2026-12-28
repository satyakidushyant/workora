using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Overtime.Commands;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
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
    private readonly ICompanySettings _settings;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OvertimeSelfServiceHandlers(IOvertimeRequestRepository requests, ISelfServiceEmployeeResolver self, IDateTimeProvider clock, IUnitOfWork unitOfWork,
        ICompanySettings settings, IEntityIdResolver ids)
    {
        _ids = ids;
        _settings = settings;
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
            return ApiResponse<OvertimeRequestDto>.Fail(error!);
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);
        // How far back overtime may be asked for is the company's setting.
        var daysBack = (int)await _settings.GetAsync(employee.CompanyId, CompanySettingCatalog.OvertimeDaysBack, cancellationToken);
        string? dateProblem = null;
        if (request.OvertimeDate < today.AddDays(-daysBack))
            dateProblem = string.Format(OvertimeMessages.AskWithinDaysOfOvertimeFormat, daysBack);
        else if (request.OvertimeDate > today.AddDays(OvertimeLimits.MaxDaysAhead))
            dateProblem = string.Format(OvertimeMessages.OvertimeCanBePlannedAtMostFormat, OvertimeLimits.MaxDaysAhead);
        else if (request.OvertimeDate < employee.HireDate)
            dateProblem = OvertimeMessages.ThatIsBeforeYouJoined;
        else if (employee.TerminationDate.HasValue && request.OvertimeDate > employee.TerminationDate.Value)
            dateProblem = OvertimeMessages.ThatIsAfterYourLastWorking;
        if (dateProblem != null)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(OvertimeMessages.CheckDate, new List<FieldError> { new("overtimeDate", dateProblem) });
        }

        if (await _requests.HasOpenRequestOnAsync(employee.Id, request.OvertimeDate, cancellationToken))
        {
            return ApiResponse<OvertimeRequestDto>.Fail(OvertimeMessages.RequestAlreadyExists,
                new List<FieldError> { new("overtimeDate", OvertimeMessages.YouAlreadyHaveOvertimeOnThis) });
        }

        var overtime = OvertimeRequest.Create(employee.CompanyId, employee.Id, request.OvertimeDate, request.StartTime, request.EndTime, request.Reason);
        await _requests.AddAsync(overtime, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _requests.GetWithEmployeeAsync(overtime.Id, cancellationToken);
        return ApiResponse<OvertimeRequestDto>.Success(await OvertimeRequestDto.FromAsync(saved!, null, _ids, cancellationToken, own: true),
            OvertimeMessages.RequestCreated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRequestDto>> Handle(CancelOvertimeCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(error!);
        }

        var overtime = await _requests.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<OvertimeRequest>(request.Id, cancellationToken), cancellationToken);
        if (overtime == null || overtime.EmployeeId != employee.Id)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(OvertimeMessages.RequestNotFound);
        }

        if (!overtime.IsPending)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(overtime.Status == OvertimeRequestStatus.Approved
                ? OvertimeMessages.ApprovedCannotCancel
                : OvertimeMessages.RequestAlreadyClosed);
        }

        overtime.Cancel();
        _requests.Update(overtime);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<OvertimeRequestDto>.Success(await OvertimeRequestDto.FromAsync(overtime, null, _ids, cancellationToken, own: true),
            OvertimeMessages.RequestCancelled);
    }
}
