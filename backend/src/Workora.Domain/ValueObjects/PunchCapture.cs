using Workora.Domain.Enums;

namespace Workora.Domain.ValueObjects;

/// <summary>
/// What was taken with a check-in or check-out: how it was made, where (with the reported accuracy and the distance from the branch)
/// and the selfie's stored file.
/// </summary>
public sealed record PunchCapture(PunchMethod Method, decimal? Latitude = null, decimal? Longitude = null, int? AccuracyMeters = null,
    int? DistanceMeters = null, string? SelfieKey = null, string? SelfieType = null);
