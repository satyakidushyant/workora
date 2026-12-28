using Workora.Application.Features.FieldTracking.Common;

namespace Workora.Application.Features.FieldTracking.DTOs;

/// <summary>A point on a day's route: kind 1 location, 2 check-in, 3 check-out.</summary>
public sealed record FieldPointDto(decimal Latitude, decimal Longitude, DateTimeOffset At, FieldPointKind Kind);

/// <summary>One person's field day: visits, route, kilometres and where they were last seen.</summary>
public sealed record FieldDayDto(
    DateOnly Date,
    Guid EmployeeId,
    string EmployeeName,
    IReadOnlyList<FieldVisitDto> Visits,
    FieldVisitDto? OpenVisit,
    decimal Km,
    IReadOnlyList<FieldPointDto> Points,
    DateTimeOffset? LastSeenAt,
    int? Battery);

/// <summary>One person on the field board, with their company (FR-27.4: the board may cover several companies).</summary>
public sealed record FieldPersonDto(
    Guid EmployeeId,
    string EmployeeName,
    string EmployeeCode,
    DateTimeOffset LastSeenAt,
    decimal LastLatitude,
    decimal LastLongitude,
    bool Online,
    string? OpenVisitClient,
    int Visits,
    decimal Km,
    int? Battery,
    Guid? CompanyUuid = null,
    string? CompanyName = null);

/// <summary>Everyone who worked in the field on a day, with totals.</summary>
public sealed record FieldBoardDto(
    DateOnly Date,
    IReadOnlyList<FieldPersonDto> People,
    int Online,
    int OnVisit,
    int Visits,
    decimal Km,
    bool CanManage);

/// <summary>A page of visits with the kilometres of every matching visit.</summary>
public sealed record FieldVisitPageDto(IReadOnlyList<FieldVisitDto> Items, int TotalCount, int PageNumber, int PageSize, decimal Km);

/// <summary>A location sent by the phone; time defaults to now, accuracy in metres.</summary>
public sealed record FieldPingInput(decimal Latitude, decimal Longitude, DateTimeOffset? RecordedAt, decimal? AccuracyMeters, int? BatteryPercentage);

/// <summary>How many locations were stored and how many were too old or ahead of time.</summary>
public sealed record FieldPingResultDto(int Recorded, int Skipped);

/// <summary>Body of a check-out.</summary>
public sealed record CheckOutRequest(string? Notes, decimal? Latitude, decimal? Longitude);
