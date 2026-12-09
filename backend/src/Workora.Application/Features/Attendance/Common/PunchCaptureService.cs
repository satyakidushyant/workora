using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Common;

/// <summary>A location the browser reported: latitude, longitude and accuracy in metres. Both coordinates are needed; the validator says so.</summary>
public sealed record PunchLocation(decimal? Latitude, decimal? Longitude, decimal? Accuracy)
{
    /// <summary>The location of a request, or null when it sent no coordinates.</summary>
    public static PunchLocation? From(decimal? latitude, decimal? longitude, decimal? accuracy) =>
        latitude.HasValue || longitude.HasValue ? new PunchLocation(latitude, longitude, accuracy) : null;
}

/// <summary>Which captures the employee's company asks for.</summary>
public sealed record PunchCaptureRules(bool Location, bool Selfie);

/// <summary>Takes the location and selfie of a web check-in or check-out as the company asks (FR-17.1).</summary>
public interface IPunchCaptureService
{
    /// <summary>Whether the employee's company records locations and asks for selfies.</summary>
    Task<PunchCaptureRules> RulesAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the location against the branch and stores the selfie. Returns what to keep on the record, or why the punch is refused.
    /// Run it after every other check, as it stores the selfie.
    /// </summary>
    Task<(PunchCapture? Capture, string? Error)> CaptureAsync(Employee employee, PunchLocation? location, UploadedFile? selfie,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IPunchCaptureService"/>
public class PunchCaptureService : IPunchCaptureService
{
    private readonly ICompanySettings _settings;
    private readonly IFileStorageService _storage;

    public PunchCaptureService(ICompanySettings settings, IFileStorageService storage)
    {
        _settings = settings;
        _storage = storage;
    }

    public async Task<PunchCaptureRules> RulesAsync(int companyId, CancellationToken cancellationToken = default) => new(
        await _settings.GetAsync(companyId, CompanySettingCatalog.AttendanceLocation, cancellationToken) == 1m,
        await _settings.GetAsync(companyId, CompanySettingCatalog.AttendanceSelfie, cancellationToken) == 1m);

    public async Task<(PunchCapture? Capture, string? Error)> CaptureAsync(Employee employee, PunchLocation? location, UploadedFile? selfie,
        CancellationToken cancellationToken = default)
    {
        var rules = await RulesAsync(employee.CompanyId, cancellationToken);
        decimal? latitude = null, longitude = null;
        int? accuracy = null, distance = null;
        if (rules.Location)
        {
            if (location == null) return (null, PunchCaptureMessages.LocationNeeded);
            accuracy = location.Accuracy is { } a ? (int)Math.Round(a) : null;
            if (accuracy > PunchCaptureLimits.MaxAccuracyMeters)
            {
                return (null, string.Format(PunchCaptureMessages.LocationTooRoughFormat, accuracy));
            }

            latitude = Math.Round(location.Latitude!.Value, 8);
            longitude = Math.Round(location.Longitude!.Value, 8);
            var branch = employee.Branch;
            if (branch is { Latitude: { } bLat, Longitude: { } bLon })
            {
                distance = PunchGeo.DistanceMeters(bLat, bLon, latitude.Value, longitude.Value);
                var allowance = Math.Min(accuracy ?? 0, PunchCaptureLimits.AccuracyAllowanceMeters);
                if (branch.GeofenceRadiusMeters is { } radius && distance - allowance > radius)
                {
                    return (null, string.Format(PunchCaptureMessages.TooFarFormat, distance, branch.Name, radius));
                }
            }
        }

        string? key = null, type = null;
        if (rules.Selfie)
        {
            if (selfie == null || selfie.Length == 0) return (null, PunchCaptureMessages.SelfieNeeded);

            // The type comes from the bytes, not the name or the browser's word for it.
            using var buffer = new MemoryStream();
            await selfie.Content.CopyToAsync(buffer, cancellationToken);
            type = FieldFileRules.Sniff(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, FieldFileRules.HeaderBytes)));
            if (type == null) return (null, PunchCaptureMessages.SelfieNotImage);
            buffer.Position = 0;
            key = await _storage.UploadAsync(buffer, "selfie" + Path.GetExtension(selfie.FileName).ToLowerInvariant(), PunchCaptureLimits.StorageModule,
                cancellationToken);
        }

        return (new PunchCapture(PunchMethod.Web, latitude, longitude, accuracy, distance, key, type), null);
    }
}

/// <summary>Distances on the earth's surface.</summary>
public static class PunchGeo
{
    private const double EarthRadiusMeters = 6_371_000d;

    /// <summary>Metres between two points (haversine), rounded.</summary>
    public static int DistanceMeters(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
    {
        static double Rad(decimal degrees) => (double)degrees * Math.PI / 180d;
        var dLat = Rad(lat2 - lat1);
        var dLon = Rad(lon2 - lon1);
        var h = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return (int)Math.Round(2 * EarthRadiusMeters * Math.Asin(Math.Min(1d, Math.Sqrt(h))));
    }
}
