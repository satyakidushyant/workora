using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Holidays.Queries;
using Workora.Application.Features.Leave.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Handlers;

/// <summary>Handler for reading the holiday calendar and the weekly days off.</summary>
public class HolidayQueryHandlers :
    IRequestHandler<GetHolidaysQuery, ApiResponse<HolidayCalendarDto>>,
    IRequestHandler<GetHolidayQuery, ApiResponse<HolidayDto>>,
    IRequestHandler<GetWeeklyOffQuery, ApiResponse<WeeklyOffDto>>
{
    private readonly IHolidayRepository _holidays;
    private readonly IBranchRepository _branches;
    private readonly IGenericRepository<SystemSetting> _settings;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;
    private readonly IWeeklyOffPolicyRepository _policies;

    /// <summary>Initializes a new instance of the handler.</summary>
    public HolidayQueryHandlers(IHolidayRepository holidays, IBranchRepository branches, IGenericRepository<SystemSetting> settings,
        ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, ITenantContext tenant, IWeeklyOffPolicyRepository policies)
    {
        _policies = policies;
        _holidays = holidays;
        _branches = branches;
        _settings = settings;
        _self = self;
        _currentUser = currentUser;
        _tenant = tenant;
    }

    /// <summary>The company's weekly days off (Sunday when nothing is set).</summary>
    internal static async Task<WeeklyOffDto> WeeklyOffAsync(IGenericRepository<SystemSetting> settings, int companyId, CancellationToken cancellationToken)
    {
        var setting = await settings.GetFirstOrDefaultAsync(s => s.CompanyId == companyId && s.Key == HolidayLimits.WeeklyOffSettingKey, cancellationToken);
        var weeklyOff = WeeklyOff.Parse(setting?.Value);
        return new WeeklyOffDto(weeklyOff.Days, weeklyOff.AlternateSaturdays);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HolidayCalendarDto>> Handle(GetHolidaysQuery request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        if (companyId == null) return ApiResponse<HolidayCalendarDto>.Fail(HolidayMessages.NoCompany);

        var canManage = _currentUser.HasPermission(PolicyNames.Holidays.Manage);
        int? branchId = null;
        var branchUuid = request.BranchId;
        if (branchUuid.HasValue)
        {
            var branch = await _branches.GetByUuidAsync(branchUuid.Value, cancellationToken);
            if (branch == null || branch.CompanyId != companyId) return ApiResponse<HolidayCalendarDto>.Fail(HolidayMessages.BranchNotFound);
            branchId = branch.Id;
        }
        else if (!canManage)
        {
            // Everyone else sees what applies to them: company-wide holidays and their own branch's.
            var (employee, _) = await _self.ResolveAsync(cancellationToken);
            if (employee != null && employee.CompanyId == companyId)
            {
                branchId = employee.BranchId;
                branchUuid = (await _branches.GetByIdAsync(employee.BranchId, cancellationToken))?.Uuid;
            }
        }

        var holidays = await _holidays.GetHolidaysAsync(request.Year, branchId, companyId, cancellationToken);
        return ApiResponse<HolidayCalendarDto>.Success(new HolidayCalendarDto(request.Year, branchUuid,
            holidays.Select(HolidayDto.From).ToList(),
            WeeklyOffResolver.ToDto(await WeeklyOffResolver.ResolveAsync(_settings, _policies, companyId.Value, branchId, cancellationToken)), canManage));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HolidayDto>> Handle(GetHolidayQuery request, CancellationToken cancellationToken)
    {
        var holiday = await _holidays.GetDetailAsync(request.Id, cancellationToken);
        return holiday == null || holiday.CompanyId != _tenant.ResolveCompanyId()
            ? ApiResponse<HolidayDto>.Fail(HolidayMessages.NotFound)
            : ApiResponse<HolidayDto>.Success(HolidayDto.From(holiday));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<WeeklyOffDto>> Handle(GetWeeklyOffQuery request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        return companyId == null
            ? ApiResponse<WeeklyOffDto>.Fail(HolidayMessages.NoCompany)
            : ApiResponse<WeeklyOffDto>.Success(await WeeklyOffAsync(_settings, companyId.Value, cancellationToken));
    }
}
