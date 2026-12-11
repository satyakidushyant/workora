using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.FieldTracking.Common;

/// <summary>Kind of point on a day's route.</summary>
public enum FieldPointKind
{
    /// <summary>A location the phone sent.</summary>
    Ping = 1,

    /// <summary>Where a visit was checked in.</summary>
    CheckIn = 2,

    /// <summary>Where a visit was checked out.</summary>
    CheckOut = 3,
}

/// <summary>A place someone was at a time; accuracy in metres when known.</summary>
public sealed record GeoPoint(decimal Latitude, decimal Longitude, DateTimeOffset At, double? AccuracyMeters = null, FieldPointKind Kind = FieldPointKind.Ping);

/// <summary>Works out distances and routes from locations. Pure.</summary>
public static class FieldRoute
{
    private const double EarthRadiusKm = 6371.0088;

    private static double Radians(double degrees) => degrees * Math.PI / 180;

    /// <summary>Great-circle distance in kilometres (haversine).</summary>
    public static double DistanceKm(GeoPoint a, GeoPoint b)
    {
        double lat1 = Radians((double)a.Latitude), lat2 = Radians((double)b.Latitude);
        double dLat = lat2 - lat1, dLon = Radians((double)b.Longitude - (double)a.Longitude);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    /// <summary>
    /// Kilometres along the points in time order. Points less accurate than <see cref="FieldLimits.MaxAccuracyMeters"/> are
    /// left out; a hop faster than <see cref="FieldLimits.MaxSpeedKmh"/> is a bad fix and is skipped; hops shorter than
    /// <see cref="FieldLimits.MinHopKm"/> are jitter, so the route waits at the last point until the person really moves.
    /// </summary>
    public static decimal RouteKm(IEnumerable<GeoPoint> points)
    {
        GeoPoint? anchor = null;
        double km = 0;
        foreach (var p in points.Where(p => p.AccuracyMeters is not > FieldLimits.MaxAccuracyMeters).OrderBy(p => p.At))
        {
            if (anchor == null) { anchor = p; continue; }
            var hop = DistanceKm(anchor, p);
            if (hop < FieldLimits.MinHopKm) continue;
            var hours = (p.At - anchor.At).TotalHours;
            if (hours <= 0 || hop / hours > FieldLimits.MaxSpeedKmh) continue;
            km += hop;
            anchor = p;
        }
        return Math.Round((decimal)km, FieldLimits.KmDecimals);
    }
}

/// <summary>Workora's working days, on India time.</summary>
public static class FieldDay
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(FieldLimits.UtcOffsetHours);

    /// <summary>Today's date on India time.</summary>
    public static DateOnly Today(DateTimeOffset utcNow) => DateOnly.FromDateTime(utcNow.ToOffset(Offset).DateTime);

    /// <summary>The field day (India time) a moment falls on, such as a visit's check-in.</summary>
    public static DateOnly DateOf(DateTimeOffset moment) => DateOnly.FromDateTime(moment.ToOffset(Offset).DateTime);

    /// <summary>The start of the day and the start of the next day, in UTC (the database stores UTC only).</summary>
    public static (DateTimeOffset From, DateTimeOffset To) Bounds(DateOnly date)
    {
        var from = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), Offset).ToUniversalTime();
        return (from, from.AddDays(1));
    }

    /// <summary>The start of the first day and the start of the day after the last.</summary>
    public static (DateTimeOffset From, DateTimeOffset To) Bounds(DateOnly from, DateOnly to) => (Bounds(from).From, Bounds(to).To);
}
