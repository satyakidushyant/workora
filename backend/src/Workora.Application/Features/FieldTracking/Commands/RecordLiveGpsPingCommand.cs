using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Commands;

/// <summary>
/// Command to report periodic GPS telemetry from mobile device.
/// </summary>
public record RecordLiveGpsPingCommand(
    int EmployeeId,
    decimal Latitude,
    decimal Longitude,
    decimal AccuracyMeters,
    int BatteryPercentage) : IRequest<ApiResponse<bool>>;
