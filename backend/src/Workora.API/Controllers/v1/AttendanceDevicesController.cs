using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.AttendanceDevices.Commands;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Application.Features.AttendanceDevices.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>The active company's attendance devices, their keys and the punches received (FR-17.2, FR-17.7).</summary>
[ApiController]
[Route("api/v1/attendance-devices")]
[RequiresModule(ModuleCodes.Attendance)]
[Authorize(Policy = PolicyNames.Attendance.Manage)]
public class AttendanceDevicesController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttendanceDevicesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Devices

    /// <summary>The company's devices.</summary>
    [HttpGet]
    public async Task<ApiResponse<List<AttendanceDeviceDto>>> GetDevices(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAttendanceDevicesQuery(), cancellationToken);

    /// <summary>Registers a device and returns its key, which is shown only this once.</summary>
    [HttpPost]
    public async Task<ApiResponse<IssuedDeviceKeyDto>> Register([FromBody] RegisterAttendanceDeviceCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>Changes a device's name, serial number and branch.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ApiResponse<AttendanceDeviceDto>> Update(Guid id, [FromBody] UpdateAttendanceDeviceCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>Issues a new key; the old one stops working.</summary>
    [HttpPost("{id:guid}/rotate-key")]
    public async Task<ApiResponse<IssuedDeviceKeyDto>> RotateKey(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RotateDeviceKeyCommand(id), cancellationToken);

    /// <summary>Turns a device off; it can no longer send punches.</summary>
    [HttpPost("{id:guid}/deactivate")]
    public async Task<ApiResponse<AttendanceDeviceDto>> Deactivate(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetDeviceActiveCommand(id, false), cancellationToken);

    /// <summary>Turns a device back on.</summary>
    [HttpPost("{id:guid}/activate")]
    public async Task<ApiResponse<AttendanceDeviceDto>> Activate(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetDeviceActiveCommand(id, true), cancellationToken);

    #endregion

    #region Punches

    /// <summary>Received punches, newest first.</summary>
    [HttpGet("punches")]
    public async Task<ApiResponse<AttendancePunchPageDto>> GetPunches([FromQuery] GetAttendancePunchesQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>Uploads punches, for example from a device's export file.</summary>
    [HttpPost("punches/upload")]
    public async Task<ApiResponse<PunchBatchResultDto>> Upload([FromBody] UploadPunchesCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
