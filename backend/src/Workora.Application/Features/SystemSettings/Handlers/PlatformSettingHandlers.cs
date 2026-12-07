using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Application.Features.SystemSettings.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SystemSettings.Handlers;

/// <summary>
/// Handler for the platform defaults (<c>platform_settings</c>), changed by Workora staff from the admin panel. A company that has not
/// chosen its own value of a setting uses the platform default at once. Settings without <see cref="CompanySetting.PlatformDefault"/>
/// (the leave year) are chosen by each company only and are not listed.
/// </summary>
public class PlatformSettingHandlers :
    IRequestHandler<GetPlatformSettingsQuery, ApiResponse<CompanySettingsDto>>,
    IRequestHandler<UpdatePlatformSettingsCommand, ApiResponse<CompanySettingsDto>>
{
    private readonly IPlatformSettingRepository _platform;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public PlatformSettingHandlers(IPlatformSettingRepository platform, IUnitOfWork unitOfWork)
    {
        _platform = platform;
        _unitOfWork = unitOfWork;
    }

    private async Task<CompanySettingsDto> ReadAsync(CancellationToken cancellationToken)
    {
        var stored = await _platform.GetValuesAsync(cancellationToken);
        var groups = CompanySettingCatalog.All
            .Where(s => s.PlatformDefault)
            .GroupBy(s => s.Group)
            .Select(g => new CompanySettingGroupDto(g.Key, g.Select(s => CompanySettingDto.From(s, stored.GetValueOrDefault(s.Key), s.Default)).ToList()))
            .ToList();
        return new CompanySettingsDto(groups, CanManage: true);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanySettingsDto>> Handle(GetPlatformSettingsQuery request, CancellationToken cancellationToken) =>
        ApiResponse<CompanySettingsDto>.Success(await ReadAsync(cancellationToken), SystemSettingMessages.PlatformListed);

    /// <inheritdoc />
    public async Task<ApiResponse<CompanySettingsDto>> Handle(UpdatePlatformSettingsCommand request, CancellationToken cancellationToken)
    {
        var (errors, changes) = CompanySettingRules.Check(request.Values, platform: true);
        if (errors.Count > 0) return ApiResponse<CompanySettingsDto>.Fail(errors.Count == 1 ? errors[0].Message : SystemSettingMessages.CheckValues, errors);

        foreach (var (setting, value) in changes)
        {
            // A reset keeps the row with no value, so the key stays unique and who reset it is kept.
            var text = value is { } v ? CompanySetting.Store(v) : null;
            var row = await _platform.GetByKeyAsync(setting.Key, cancellationToken);
            if (row == null)
            {
                if (text != null) await _platform.AddAsync(PlatformSetting.Create(setting.Key, text), cancellationToken);
            }
            else
            {
                row.Change(text);
            }
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CompanySettingsDto>.Success(await ReadAsync(cancellationToken), SystemSettingMessages.PlatformUpdated);
    }
}
