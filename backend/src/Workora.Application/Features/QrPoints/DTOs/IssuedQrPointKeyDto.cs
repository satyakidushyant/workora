namespace Workora.Application.Features.QrPoints.DTOs;

/// <summary>A point with its new display key, which is shown only this once.</summary>
/// <param name="Point">The point.</param>
/// <param name="DisplayKey">The display key for the gate screen's link.</param>
public sealed record IssuedQrPointKeyDto(QrPointDto Point, string DisplayKey);
