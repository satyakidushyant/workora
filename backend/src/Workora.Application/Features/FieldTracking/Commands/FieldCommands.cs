using MediatR;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Commands;

/// <summary>Checks the signed-in employee in at a client, where they are now.</summary>
public sealed record CheckInCommand(string ClientName, string Purpose, decimal Latitude, decimal Longitude, decimal? AccuracyMeters = null,
    string? Address = null) : IRequest<ApiResponse<FieldVisitDto>>;

/// <summary>Checks the signed-in employee out of their visit.</summary>
public sealed record CheckOutCommand(Guid Id, string? Notes, decimal? Latitude, decimal? Longitude) : IRequest<ApiResponse<FieldVisitDto>>;

/// <summary>Stores locations sent by the signed-in employee's phone.</summary>
public sealed record RecordPingsCommand(IReadOnlyList<FieldPingInput> Pings) : IRequest<ApiResponse<FieldPingResultDto>>;
