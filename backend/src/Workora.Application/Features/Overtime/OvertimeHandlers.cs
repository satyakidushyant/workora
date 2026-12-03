using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime;

/// <summary>Works out the signed-in user as an overtime reviewer.</summary>
public sealed class OvertimeReviewerResolver
{
    private readonly SelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the <see cref="OvertimeReviewerResolver"/> class.</summary>
    public OvertimeReviewerResolver(SelfServiceEmployeeResolver self, ICurrentUserService currentUser)
    {
        _self = self;
        _currentUser = currentUser;
    }

    /// <summary>The signed-in user as a reviewer.</summary>
    public async Task<OvertimeReviewer> ResolveAsync(CancellationToken ct)
    {
        var (employee, _) = await _self.ResolveAsync(ct);
        return new OvertimeReviewer(employee?.Id, _currentUser.HasPermission("overtime.manage"), _currentUser.HasPermission("overtime.approve"));
    }
}

/// <summary>Handler for the overtime queries.</summary>
public class OvertimeQueryHandlers :
    IRequestHandler<GetOvertimeListQuery, ApiResponse<OvertimePageDto>>,
    IRequestHandler<GetMyOvertimeQuery, ApiResponse<IReadOnlyList<OvertimeRequestDto>>>
{
    private readonly IOvertimeRequestRepository _requests;
    private readonly OvertimeReviewerResolver _reviewers;
    private readonly SelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OvertimeQueryHandlers(IOvertimeRequestRepository requests, OvertimeReviewerResolver reviewers, SelfServiceEmployeeResolver self, ITenantContext tenant)
    {
        _requests = requests;
        _reviewers = reviewers;
        _self = self;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimePageDto>> Handle(GetOvertimeListQuery request, CancellationToken ct)
    {
        var reviewer = await _reviewers.ResolveAsync(ct);
        if (!reviewer.IsHr && reviewer.EmployeeId == null)
        {
            return ApiResponse<OvertimePageDto>.Success(new OvertimePageDto(new List<OvertimeRequestDto>(), 0, request.PageNumber, request.PageSize, 0));
        }

        var companyId = _tenant.ResolveCompanyId(request.CompanyId) ?? -1;
        var (items, total, hours) = await _requests.GetPagedAsync(companyId, request.Status, request.FromDate, request.ToDate,
            reviewer.IsHr ? null : reviewer.EmployeeId, request.SearchTerm, request.PageNumber, request.PageSize, ct);
        return ApiResponse<OvertimePageDto>.Success(new OvertimePageDto(
            items.Select(o => OvertimeRequestDto.From(o, reviewer)).ToList(), total, request.PageNumber, request.PageSize, hours));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<OvertimeRequestDto>>> Handle(GetMyOvertimeQuery request, CancellationToken ct)
    {
        var (employee, error) = await _self.ResolveAsync(ct);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<OvertimeRequestDto>>.Fail(error!.Value.GetDescription());
        }

        var items = await _requests.GetByEmployeeIdAsync(employee.Id, ct);
        return ApiResponse<IReadOnlyList<OvertimeRequestDto>>.Success(items.Select(o => OvertimeRequestDto.From(o, null, own: true)).ToList());
    }
}

/// <summary>Handler for the employee's own overtime commands.</summary>
public class OvertimeSelfServiceHandlers :
    IRequestHandler<CreateOvertimeCommand, ApiResponse<OvertimeRequestDto>>,
    IRequestHandler<CancelOvertimeCommand, ApiResponse<OvertimeRequestDto>>
{
    private readonly IOvertimeRequestRepository _requests;
    private readonly SelfServiceEmployeeResolver _self;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OvertimeSelfServiceHandlers(IOvertimeRequestRepository requests, SelfServiceEmployeeResolver self, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _requests = requests;
        _self = self;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRequestDto>> Handle(CreateOvertimeCommand request, CancellationToken ct)
    {
        var (employee, error) = await _self.ResolveAsync(ct);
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

        if (await _requests.HasOpenRequestOnAsync(employee.Id, request.OvertimeDate, ct))
        {
            return ApiResponse<OvertimeRequestDto>.Fail(ResponseMessage.OvertimeRequestAlreadyExists.GetDescription(),
                new List<FieldError> { new("overtimeDate", "You already have overtime on this day.") });
        }

        var overtime = OvertimeRequest.Create(employee.CompanyId, employee.Id, request.OvertimeDate, request.StartTime, request.EndTime, request.Reason);
        await _requests.AddAsync(overtime, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        var saved = await _requests.GetWithEmployeeAsync(overtime.Id, ct);
        return ApiResponse<OvertimeRequestDto>.Success(OvertimeRequestDto.From(saved!, null, own: true),
            ResponseMessage.OvertimeRequestCreated.GetDescription());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRequestDto>> Handle(CancelOvertimeCommand request, CancellationToken ct)
    {
        var (employee, error) = await _self.ResolveAsync(ct);
        if (employee == null)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(error!.Value.GetDescription());
        }

        var overtime = await _requests.GetWithEmployeeAsync(request.Id, ct);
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
        await _unitOfWork.SaveChangesAsync(ct);
        return ApiResponse<OvertimeRequestDto>.Success(OvertimeRequestDto.From(overtime, null, own: true),
            ResponseMessage.OvertimeRequestCancelled.GetDescription());
    }
}

/// <summary>Handler for <see cref="ReviewOvertimeCommand"/>.</summary>
public class ReviewOvertimeCommandHandler : IRequestHandler<ReviewOvertimeCommand, ApiResponse<OvertimeRequestDto>>
{
    private readonly IOvertimeRequestRepository _requests;
    private readonly OvertimeReviewerResolver _reviewers;
    private readonly SelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReviewOvertimeCommandHandler(IOvertimeRequestRepository requests, OvertimeReviewerResolver reviewers, SelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _requests = requests;
        _reviewers = reviewers;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRequestDto>> Handle(ReviewOvertimeCommand request, CancellationToken ct)
    {
        var reviewer = await _reviewers.ResolveAsync(ct);
        var overtime = await _requests.GetWithEmployeeAsync(request.Id, ct);
        if (overtime == null || !reviewer.CanSee(overtime))
        {
            return ApiResponse<OvertimeRequestDto>.Fail(ResponseMessage.OvertimeRequestNotFound.GetDescription());
        }

        if (overtime.EmployeeId == reviewer.EmployeeId)
        {
            return ApiResponse<OvertimeRequestDto>.Fail(ResponseMessage.CannotReviewOwnRequest.GetDescription());
        }

        if (!overtime.IsPending)
        {
            return ApiResponse<OvertimeRequestDto>.Fail((request.Approve
                ? ResponseMessage.OvertimeOnlyPendingCanBeApproved : ResponseMessage.OvertimeOnlyPendingCanBeRejected).GetDescription());
        }

        if (!reviewer.CanReview(overtime))
        {
            return ApiResponse<OvertimeRequestDto>.Fail(ResponseMessage.OvertimeRequestNotFound.GetDescription());
        }

        var userId = await _self.CurrentUserIdAsync(ct);
        if (request.Approve)
            overtime.Approve(userId, request.Comments);
        else
            overtime.Reject(userId, request.Comments!);

        _requests.Update(overtime);
        await _unitOfWork.SaveChangesAsync(ct);
        return ApiResponse<OvertimeRequestDto>.Success(OvertimeRequestDto.From(overtime, reviewer),
            (request.Approve ? ResponseMessage.OvertimeRequestApproved : ResponseMessage.OvertimeRequestRejected).GetDescription());
    }
}
