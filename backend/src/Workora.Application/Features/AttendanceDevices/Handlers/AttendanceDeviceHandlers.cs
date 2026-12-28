using MediatR;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.AttendanceDevices.Commands;
using Workora.Application.Features.AttendanceDevices.Common;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Application.Features.AttendanceDevices.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.AttendanceDevices.Handlers;

/// <summary>Registering and managing the active company's devices, its punch log and HR uploads (FR-17.2, FR-17.7).</summary>
public class AttendanceDeviceHandlers :
    IRequestHandler<GetAttendanceDevicesQuery, ApiResponse<List<AttendanceDeviceDto>>>,
    IRequestHandler<GetAttendancePunchesQuery, ApiResponse<AttendancePunchPageDto>>,
    IRequestHandler<RegisterAttendanceDeviceCommand, ApiResponse<IssuedDeviceKeyDto>>,
    IRequestHandler<UpdateAttendanceDeviceCommand, ApiResponse<AttendanceDeviceDto>>,
    IRequestHandler<RotateDeviceKeyCommand, ApiResponse<IssuedDeviceKeyDto>>,
    IRequestHandler<SetDeviceActiveCommand, ApiResponse<AttendanceDeviceDto>>,
    IRequestHandler<UploadPunchesCommand, ApiResponse<PunchBatchResultDto>>
{
    private readonly IAttendanceDeviceRepository _devices;
    private readonly IGenericRepository<Branch> _branches;
    private readonly IPunchProcessor _punches;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;

    public AttendanceDeviceHandlers(IAttendanceDeviceRepository devices, IGenericRepository<Branch> branches, IPunchProcessor punches,
        ITenantContext tenant, IUnitOfWork unitOfWork, IDateTimeProvider clock, IEntityIdResolver ids)
    {
        _ids = ids;
        _devices = devices;
        _branches = branches;
        _punches = punches;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    public async Task<ApiResponse<List<AttendanceDeviceDto>>> Handle(GetAttendanceDevicesQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<List<AttendanceDeviceDto>>.Fail(AttendanceDeviceMessages.NoCompany);
        var devices = await _devices.ListAsync(companyId, cancellationToken);
        return ApiResponse<List<AttendanceDeviceDto>>.Success(devices.Select(AttendanceDeviceDto.From).ToList());
    }

    public async Task<ApiResponse<AttendancePunchPageDto>> Handle(GetAttendancePunchesQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<AttendancePunchPageDto>.Fail(AttendanceDeviceMessages.NoCompany);
        var (items, total) = await _devices.GetPunchesPagedAsync(companyId, await _ids.FilterIdAsync<AttendanceDevice>(request.DeviceId, cancellationToken), request.Outcome, request.Date, request.PageNumber,
            request.PageSize, cancellationToken);
        return ApiResponse<AttendancePunchPageDto>.Success(new AttendancePunchPageDto(items.Select(AttendancePunchDto.From).ToList(), total,
            request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse<IssuedDeviceKeyDto>> Handle(RegisterAttendanceDeviceCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<IssuedDeviceKeyDto>.Fail(AttendanceDeviceMessages.NoCompany);
        var name = request.Name.Trim();
        if (await _devices.CountAsync(companyId, cancellationToken) >= AttendanceDeviceLimits.MaxDevicesPerCompany)
        {
            return ApiResponse<IssuedDeviceKeyDto>.Fail(string.Format(AttendanceDeviceMessages.TooManyDevicesFormat, AttendanceDeviceLimits.MaxDevicesPerCompany));
        }

        if (await _devices.NameTakenAsync(companyId, name, null, cancellationToken)) return ApiResponse<IssuedDeviceKeyDto>.Fail(AttendanceDeviceMessages.NameTaken);
        var (branchOk, branch) = await BranchAsync(request.BranchId, companyId, cancellationToken);
        if (!branchOk) return ApiResponse<IssuedDeviceKeyDto>.Fail(AttendanceDeviceMessages.BranchNotFound, [new FieldError(nameof(request.BranchId), AttendanceDeviceMessages.BranchNotFound)]);

        var (key, prefix, hash) = DeviceKeys.Issue();
        var device = AttendanceDevice.Create(companyId, branch?.Id, name, Clean(request.SerialNumber), prefix, hash, _clock.UtcNow);
        await _devices.AddAsync(device, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _devices.GetForCompanyAsync(device.Id, companyId, cancellationToken) ?? device;
        return ApiResponse<IssuedDeviceKeyDto>.Success(new IssuedDeviceKeyDto(AttendanceDeviceDto.From(saved), key), AttendanceDeviceMessages.Registered);
    }

    public async Task<ApiResponse<AttendanceDeviceDto>> Handle(UpdateAttendanceDeviceCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<AttendanceDeviceDto>.Fail(AttendanceDeviceMessages.NoCompany);
        var device = await _devices.GetForCompanyAsync(await _ids.IdOrNoMatchAsync<AttendanceDevice>(request.Id, cancellationToken), companyId, cancellationToken);
        if (device == null) return ApiResponse<AttendanceDeviceDto>.Fail(AttendanceDeviceMessages.NotFound);
        var name = request.Name.Trim();
        if (await _devices.NameTakenAsync(companyId, name, device.Id, cancellationToken)) return ApiResponse<AttendanceDeviceDto>.Fail(AttendanceDeviceMessages.NameTaken);
        var (branchOk, branch) = await BranchAsync(request.BranchId, companyId, cancellationToken);
        if (!branchOk) return ApiResponse<AttendanceDeviceDto>.Fail(AttendanceDeviceMessages.BranchNotFound, [new FieldError(nameof(request.BranchId), AttendanceDeviceMessages.BranchNotFound)]);

        device.Update(branch?.Id, name, Clean(request.SerialNumber));
        _devices.Update(device);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _devices.GetForCompanyAsync(device.Id, companyId, cancellationToken) ?? device;
        return ApiResponse<AttendanceDeviceDto>.Success(AttendanceDeviceDto.From(saved), AttendanceDeviceMessages.Updated);
    }

    public async Task<ApiResponse<IssuedDeviceKeyDto>> Handle(RotateDeviceKeyCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<IssuedDeviceKeyDto>.Fail(AttendanceDeviceMessages.NoCompany);
        var device = await _devices.GetForCompanyAsync(await _ids.IdOrNoMatchAsync<AttendanceDevice>(request.Id, cancellationToken), companyId, cancellationToken);
        if (device == null) return ApiResponse<IssuedDeviceKeyDto>.Fail(AttendanceDeviceMessages.NotFound);

        var (key, prefix, hash) = DeviceKeys.Issue();
        device.RotateKey(prefix, hash, _clock.UtcNow);
        _devices.Update(device);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<IssuedDeviceKeyDto>.Success(new IssuedDeviceKeyDto(AttendanceDeviceDto.From(device), key), AttendanceDeviceMessages.KeyRotated);
    }

    public async Task<ApiResponse<AttendanceDeviceDto>> Handle(SetDeviceActiveCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<AttendanceDeviceDto>.Fail(AttendanceDeviceMessages.NoCompany);
        var device = await _devices.GetForCompanyAsync(await _ids.IdOrNoMatchAsync<AttendanceDevice>(request.Id, cancellationToken), companyId, cancellationToken);
        if (device == null) return ApiResponse<AttendanceDeviceDto>.Fail(AttendanceDeviceMessages.NotFound);

        device.SetActive(request.Active);
        _devices.Update(device);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<AttendanceDeviceDto>.Success(AttendanceDeviceDto.From(device),
            request.Active ? AttendanceDeviceMessages.Activated : AttendanceDeviceMessages.Deactivated);
    }

    public async Task<ApiResponse<PunchBatchResultDto>> Handle(UploadPunchesCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<PunchBatchResultDto>.Fail(AttendanceDeviceMessages.NoCompany);
        var deviceId = await _ids.FilterIdAsync<AttendanceDevice>(request.DeviceId, cancellationToken);
        if (deviceId is int id && await _devices.GetForCompanyAsync(id, companyId, cancellationToken) == null)
        {
            return ApiResponse<PunchBatchResultDto>.Fail(AttendanceDeviceMessages.NotFound);
        }

        var result = await _punches.ProcessAsync(companyId, deviceId, PunchSource.Upload, request.Punches, cancellationToken);
        return ApiResponse<PunchBatchResultDto>.Success(result, AttendanceDeviceMessages.PunchesReceived);
    }

    private async Task<(bool Ok, Branch? Branch)> BranchAsync(Guid? branchId, int companyId, CancellationToken cancellationToken)
    {
        if (branchId is not Guid uuid) return (true, null);
        var branch = await _branches.GetFirstOrDefaultAsync(b => b.Uuid == uuid, cancellationToken);
        return branch != null && branch.CompanyId == companyId ? (true, branch) : (false, null);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>What a device itself calls: connecting and sending punches with its key (FR-17.7).</summary>
public class DeviceEndpointHandlers :
    IRequestHandler<DeviceHelloQuery, ApiResponse<DeviceHelloDto>>,
    IRequestHandler<ReceiveDevicePunchesCommand, ApiResponse<PunchBatchResultDto>>
{
    private readonly IDeviceGate _gate;
    private readonly IAttendanceDeviceRepository _devices;
    private readonly IPunchProcessor _punches;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<DeviceEndpointHandlers> _logger;

    public DeviceEndpointHandlers(IDeviceGate gate, IAttendanceDeviceRepository devices, IPunchProcessor punches, IUnitOfWork unitOfWork,
        IDateTimeProvider clock, ILogger<DeviceEndpointHandlers> logger)
    {
        _gate = gate;
        _devices = devices;
        _punches = punches;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    public async Task<ApiResponse<DeviceHelloDto>> Handle(DeviceHelloQuery request, CancellationToken cancellationToken)
    {
        var (device, company, error) = await _gate.OpenAsync(request.Key, cancellationToken);
        if (device == null) return ApiResponse<DeviceHelloDto>.Fail(error!);

        var now = _clock.UtcNow;
        device.Seen(now, null);
        _devices.Update(device);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var branch = (await _devices.GetForCompanyAsync(device.Id, device.CompanyId, cancellationToken))?.Branch?.Name;
        return ApiResponse<DeviceHelloDto>.Success(new DeviceHelloDto(device.Name, company!, branch, now), AttendanceDeviceMessages.Connected);
    }

    public async Task<ApiResponse<PunchBatchResultDto>> Handle(ReceiveDevicePunchesCommand request, CancellationToken cancellationToken)
    {
        var (device, _, error) = await _gate.OpenAsync(request.Key, cancellationToken);
        if (device == null) return ApiResponse<PunchBatchResultDto>.Fail(error!);

        var now = _clock.UtcNow;
        var newest = request.Punches.Max(p => p.PunchedAt).ToUniversalTime();
        device.Seen(now, newest > now ? now : newest);
        _devices.Update(device);
        var result = await _punches.ProcessAsync(device.CompanyId, device.Id, PunchSource.Device, request.Punches, cancellationToken);
        _logger.LogInformation(AttendanceDeviceLogMessages.PunchesProcessed, device.CompanyId, result.Received, device.Id, result.Applied,
            result.Duplicates, result.UnknownEmployees, result.NotEmployed, result.OutOfRange);
        return ApiResponse<PunchBatchResultDto>.Success(result, AttendanceDeviceMessages.PunchesReceived);
    }
}
