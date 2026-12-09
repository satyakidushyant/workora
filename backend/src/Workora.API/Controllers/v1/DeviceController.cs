using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.AttendanceDevices.Commands;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Application.Features.AttendanceDevices.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// What an attendance device calls. It signs in with its own key in the <c>X-Device-Key</c> header, not as a person; the key says
/// which organization and company the punches belong to (FR-17.7). The module gate lets these calls through, as they carry no
/// tenant; the device check refuses them when the organization's plan has no Attendance.
/// </summary>
[ApiController]
[Route("api/v1/device")]
[AllowAnonymous]
[RequiresModule(ModuleCodes.Attendance)]
public class DeviceController : ControllerBase
{
    private readonly IMediator _mediator;

    public DeviceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Device

    /// <summary>Checks the key and returns the device, its company and the server time.</summary>
    [HttpGet("hello")]
    public async Task<ApiResponse<DeviceHelloDto>> Hello([FromHeader(Name = AttendanceDeviceLimits.KeyHeader)] string? key,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeviceHelloQuery(key), cancellationToken);

    /// <summary>Sends punches: employee code and time of each.</summary>
    [HttpPost("punches")]
    public async Task<ApiResponse<PunchBatchResultDto>> Punches([FromHeader(Name = AttendanceDeviceLimits.KeyHeader)] string? key,
        [FromBody] DevicePunchBatchRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReceiveDevicePunchesCommand(key, body.Punches ?? new List<DevicePunchDto>()), cancellationToken);

    #endregion
}

/// <summary>A batch of punches from a device.</summary>
public sealed record DevicePunchBatchRequest(List<DevicePunchDto>? Punches);
