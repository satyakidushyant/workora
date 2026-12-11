using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Holidays.Commands;
using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Leave.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Handlers;

/// <summary>Handler for adding, changing, removing and importing holidays, and setting the weekly days off.</summary>
public class HolidayCommandHandlers :
    IRequestHandler<CreateHolidayCommand, ApiResponse<HolidayDto>>,
    IRequestHandler<UpdateHolidayCommand, ApiResponse<HolidayDto>>,
    IRequestHandler<DeleteHolidayCommand, ApiResponse<bool>>,
    IRequestHandler<ImportHolidaysCommand, ApiResponse<HolidayImportResultDto>>,
    IRequestHandler<UpdateWeeklyOffCommand, ApiResponse<WeeklyOffDto>>
{
    private readonly IHolidayRepository _holidays;
    private readonly IBranchRepository _branches;
    private readonly IGenericRepository<SystemSetting> _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the handler.</summary>
    public HolidayCommandHandlers(IHolidayRepository holidays, IBranchRepository branches, IGenericRepository<SystemSetting> settings,
        IUnitOfWork unitOfWork, ITenantContext tenant)
    {
        _holidays = holidays;
        _branches = branches;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
    }

    private static ApiResponse<HolidayDto> FieldFail(string field, string message) =>
        ApiResponse<HolidayDto>.Fail(message, new List<FieldError> { new(field, message) });

    private static string? Note(string? description) => string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    /// <summary>The branch's internal id when it is one of the company's (null for company-wide); Ok is false otherwise.</summary>
    private async Task<(bool Ok, int? BranchId)> BranchAsync(Guid? branchUuid, int companyId, CancellationToken cancellationToken)
    {
        if (!branchUuid.HasValue) return (true, null);
        var branch = await _branches.GetByUuidAsync(branchUuid.Value, cancellationToken);
        return branch != null && branch.CompanyId == companyId ? (true, branch.Id) : (false, null);
    }

    /// <summary>Checks the branch and clashes; returns the problem (null when the holiday may be saved) and the branch's internal id.</summary>
    private async Task<(ApiResponse<HolidayDto>? Problem, int? BranchId)> CheckAsync(IHolidayFields h, int companyId, int? excludeId, CancellationToken cancellationToken)
    {
        var (ok, branchId) = await BranchAsync(h.BranchId, companyId, cancellationToken);
        if (!ok) return (FieldFail(nameof(IHolidayFields.BranchId), HolidayMessages.BranchNotFound), null);
        var clash = await _holidays.FindClashAsync(companyId, h.Date, branchId, excludeId, cancellationToken);
        return (clash == null ? null : FieldFail("date", string.Format(HolidayMessages.ClashFormat, clash.Name)), branchId);
    }

    private async Task<HolidayDto> SavedAsync(Holiday holiday, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return HolidayDto.From((await _holidays.GetDetailAsync(holiday.Uuid, cancellationToken))!);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HolidayDto>> Handle(CreateHolidayCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        if (companyId == null) return ApiResponse<HolidayDto>.Fail(HolidayMessages.NoCompany);
        var (problem, branchId) = await CheckAsync(request, companyId.Value, null, cancellationToken);
        if (problem != null) return problem;

        var holiday = Holiday.Create(companyId.Value, request.Name.Trim(), request.Date, request.Type, branchId, Note(request.Description));
        await _holidays.AddAsync(holiday, cancellationToken);
        return ApiResponse<HolidayDto>.Success(await SavedAsync(holiday, cancellationToken), HolidayMessages.Created);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HolidayDto>> Handle(UpdateHolidayCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        var holiday = await _holidays.GetDetailAsync(request.Id, cancellationToken);
        if (holiday == null || holiday.CompanyId != companyId) return ApiResponse<HolidayDto>.Fail(HolidayMessages.NotFound);
        var (problem, branchId) = await CheckAsync(request, holiday.CompanyId, holiday.Id, cancellationToken);
        if (problem != null) return problem;

        holiday.Update(request.Name.Trim(), request.Date, request.Type, branchId, Note(request.Description));
        return ApiResponse<HolidayDto>.Success(await SavedAsync(holiday, cancellationToken), HolidayMessages.Updated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteHolidayCommand request, CancellationToken cancellationToken)
    {
        var holiday = await _holidays.GetByUuidAsync(request.Id, cancellationToken);
        if (holiday == null || holiday.CompanyId != _tenant.ResolveCompanyId()) return ApiResponse<bool>.Fail(HolidayMessages.NotFound);
        _holidays.Remove(holiday);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, HolidayMessages.Deleted);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HolidayImportResultDto>> Handle(ImportHolidaysCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        if (companyId == null) return ApiResponse<HolidayImportResultDto>.Fail(HolidayMessages.NoCompany);

        // Check every branch first: a wrong branch fails the whole import, as a typo there would put holidays on the wrong people.
        var branchIds = new Dictionary<Guid, int>();
        foreach (var branchUuid in request.Holidays.Where(h => h.BranchId.HasValue).Select(h => h.BranchId!.Value).Distinct())
        {
            var (ok, branchId) = await BranchAsync(branchUuid, companyId.Value, cancellationToken);
            if (!ok)
                return ApiResponse<HolidayImportResultDto>.Fail(HolidayMessages.BranchNotFound,
                    new List<FieldError> { new("holidays", HolidayMessages.BranchNotFound) });
            branchIds[branchUuid] = branchId!.Value;
        }

        var added = new List<HolidayRequest>();
        var skipped = new List<HolidaySkipDto>();
        foreach (var h in request.Holidays.OrderBy(h => h.Date))
        {
            var name = h.Name.Trim();
            if (added.Any(a => a.Date == h.Date && (a.BranchId == null || h.BranchId == null || a.BranchId == h.BranchId)))
            {
                skipped.Add(new HolidaySkipDto(h.Date, name, HolidayMessages.ClashInImport));
                continue;
            }

            int? holidayBranchId = h.BranchId.HasValue ? branchIds[h.BranchId.Value] : null;
            var clash = await _holidays.FindClashAsync(companyId.Value, h.Date, holidayBranchId, null, cancellationToken);
            if (clash != null)
            {
                skipped.Add(new HolidaySkipDto(h.Date, name, string.Format(HolidayMessages.ClashFormat, clash.Name)));
                continue;
            }

            await _holidays.AddAsync(Holiday.Create(companyId.Value, name, h.Date, h.Type, holidayBranchId, Note(h.Description)), cancellationToken);
            added.Add(h);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<HolidayImportResultDto>.Success(new HolidayImportResultDto(added.Count, skipped),
            string.Format(HolidayMessages.ImportedFormat, added.Count, skipped.Count));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<WeeklyOffDto>> Handle(UpdateWeeklyOffCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        if (companyId == null) return ApiResponse<WeeklyOffDto>.Fail(HolidayMessages.NoCompany);

        var value = WeeklyOff.Format(request.Days, request.AlternateSaturdays);
        var setting = await _settings.GetFirstOrDefaultAsync(s => s.CompanyId == companyId && s.Key == HolidayLimits.WeeklyOffSettingKey, cancellationToken);
        if (setting == null)
        {
            await _settings.AddAsync(SystemSetting.Create(companyId.Value, HolidayLimits.WeeklyOffSettingKey, value, HolidayLimits.WeeklyOffSettingDescription), cancellationToken);
        }
        else
        {
            setting.UpdateValue(value);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = WeeklyOff.Parse(value);
        return ApiResponse<WeeklyOffDto>.Success(new WeeklyOffDto(saved.Days, saved.AlternateSaturdays), HolidayMessages.WeeklyOffUpdated);
    }
}
