using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Application.Features.SystemSettings.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SystemSettings.Handlers;

/// <summary>
/// Handler for the active company's settings (<see cref="CompanySettingCatalog"/>). The company is always the active one; only the
/// catalogue's keys can be read or written, so other <c>system_settings</c> rows (the weekly days off) are never touched here.
/// </summary>
public class CompanySettingHandlers :
    IRequestHandler<GetCompanySettingsQuery, ApiResponse<CompanySettingsDto>>,
    IRequestHandler<UpdateCompanySettingsCommand, ApiResponse<CompanySettingsDto>>
{
    private readonly ISystemSettingRepository _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;
    private readonly ILeaveRequestRepository _leave;

    /// <summary>Initializes a new instance of the handler.</summary>
    public CompanySettingHandlers(ISystemSettingRepository settings, IUnitOfWork unitOfWork, ITenantContext tenant, ICurrentUserService currentUser,
        ILeaveRequestRepository leave)
    {
        _leave = leave;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
        _currentUser = currentUser;
    }

    /// <summary>The active company, or null when there is none.</summary>
    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private async Task<CompanySettingsDto> ReadAsync(int companyId, CancellationToken cancellationToken)
    {
        var stored = (await _settings.GetCompanySettingsAsync(companyId, null, cancellationToken))
            .GroupBy(s => s.Key, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Value, StringComparer.OrdinalIgnoreCase);
        var groups = CompanySettingCatalog.All
            .GroupBy(s => s.Group)
            .Select(g => new CompanySettingGroupDto(g.Key, g.Select(s => CompanySettingDto.From(s, stored.GetValueOrDefault(s.Key))).ToList()))
            .ToList();
        return new CompanySettingsDto(groups, _currentUser.HasPermission(PolicyNames.Settings.Manage));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanySettingsDto>> Handle(GetCompanySettingsQuery request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        return companyId == null
            ? ApiResponse<CompanySettingsDto>.Fail(SystemSettingMessages.NoCompany)
            : ApiResponse<CompanySettingsDto>.Success(await ReadAsync(companyId.Value, cancellationToken), SystemSettingMessages.Listed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanySettingsDto>> Handle(UpdateCompanySettingsCommand request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<CompanySettingsDto>.Fail(SystemSettingMessages.NoCompany);

        // Every value is checked before anything is written, so a bad value saves nothing.
        var errors = new List<FieldError>();
        var changes = new List<(CompanySetting Setting, decimal? Value)>();
        foreach (var item in request.Values ?? Array.Empty<CompanySettingValueDto>())
        {
            var setting = CompanySettingCatalog.Find(item.Key);
            var field = item.Key ?? string.Empty;
            if (setting == null) errors.Add(new(field, string.Format(SystemSettingMessages.UnknownFormat, field)));
            else if (changes.Any(c => c.Setting == setting)) errors.Add(new(setting.Key, string.Format(SystemSettingMessages.ListedTwiceFormat, setting.Label)));
            else if (item.Value is { } v && setting.WholeNumber && v != decimal.Truncate(v)) errors.Add(new(setting.Key, SystemSettingMessages.WholeNumber));
            else if (item.Value is { } w && !setting.Allows(w))
                errors.Add(new(setting.Key, setting.ZeroText == null
                    ? string.Format(SystemSettingMessages.RangeFormat, CompanySettingCatalog.Amount(setting.Min), CompanySettingCatalog.Amount(setting.Max))
                    : string.Format(SystemSettingMessages.RangeOrZeroFormat, setting.ZeroText.ToLowerInvariant(), CompanySettingCatalog.Amount(setting.Min), CompanySettingCatalog.Amount(setting.Max))));
            else changes.Add((setting, item.Value));
        }
        foreach (var (setting, value) in changes.Where(c => c.Setting == CompanySettingCatalog.LeaveFollowsFinancialYear))
        {
            // Balances are kept per leave year, so the leave year stays once leave has been applied for.
            var row = await _settings.GetByKeyAsync(companyId.Value, setting.Key, cancellationToken);
            if (setting.Read(row?.Value) != (value ?? setting.Default)
                && await _leave.GetCountAsync(companyId: companyId.Value, cancellationToken: cancellationToken) > 0)
                errors.Add(new(setting.Key, SystemSettingMessages.LeaveYearFixed));
        }
        if (errors.Count > 0) return ApiResponse<CompanySettingsDto>.Fail(errors.Count == 1 ? errors[0].Message : SystemSettingMessages.CheckValues, errors);

        foreach (var (setting, value) in changes)
        {
            var row = await _settings.GetByKeyAsync(companyId.Value, setting.Key, cancellationToken);
            if (value == null)
            {
                if (row != null) _settings.Remove(row);
            }
            else if (row == null)
            {
                await _settings.AddAsync(SystemSetting.Create(companyId.Value, setting.Key, CompanySetting.Store(value.Value), setting.Label, setting.Group), cancellationToken);
            }
            else
            {
                row.UpdateValue(CompanySetting.Store(value.Value));
            }
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CompanySettingsDto>.Success(await ReadAsync(companyId.Value, cancellationToken), SystemSettingMessages.Updated);
    }
}
