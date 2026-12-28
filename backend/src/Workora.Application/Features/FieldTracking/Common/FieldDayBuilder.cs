using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.FieldTracking.Common;

/// <summary>Builds field days and the board from visits and pings. Pure.</summary>
public static class FieldDayBuilder
{
    /// <summary>The visit and ping locations in time order.</summary>
    public static List<GeoPoint> Points(IEnumerable<FieldVisit> visits, IEnumerable<FieldGpsPing> pings)
    {
        var points = pings.Select(p => new GeoPoint(p.Latitude, p.Longitude, p.RecordedAt, p.AccuracyMeters > 0 ? (double)p.AccuracyMeters : null)).ToList();
        foreach (var v in visits)
        {
            points.Add(new GeoPoint(v.CheckInLatitude, v.CheckInLongitude, v.CheckInTime, null, FieldPointKind.CheckIn));
            if (v.CheckOutTime.HasValue && v.CheckOutLatitude.HasValue && v.CheckOutLongitude.HasValue)
                points.Add(new GeoPoint(v.CheckOutLatitude.Value, v.CheckOutLongitude.Value, v.CheckOutTime.Value, null, FieldPointKind.CheckOut));
        }
        return points.OrderBy(p => p.At).ThenBy(p => p.Kind).ToList();
    }

    /// <summary>One person's day.</summary>
    public static FieldDayDto Day(DateOnly date, Employee employee, IReadOnlyList<FieldVisit> visits, IReadOnlyList<FieldGpsPing> pings,
        FieldVisit? openVisit)
    {
        var points = Points(visits, pings);
        var last = points.LastOrDefault();
        return new FieldDayDto(date, employee.Uuid, $"{employee.FirstName} {employee.LastName}".Trim(),
            visits.Select(FieldVisitDto.From).ToList(), openVisit == null ? null : FieldVisitDto.From(openVisit), FieldRoute.RouteKm(points),
            points.Select(p => new FieldPointDto(p.Latitude, p.Longitude, p.At, p.Kind)).ToList(), last?.At,
            pings.LastOrDefault(p => p.BatteryPercentage.HasValue)?.BatteryPercentage);
    }

    /// <summary>Everyone with a visit or a location on the day, by name.</summary>
    /// <param name="date">The day.</param>
    /// <param name="visits">The day's visits of the people shown.</param>
    /// <param name="pings">The day's locations of the people shown.</param>
    /// <param name="now">Now.</param>
    /// <param name="isToday">Whether the day is today (only then is anyone online).</param>
    /// <param name="canManage">Whether the caller manages field work.</param>
    /// <param name="companies">The companies of the people shown, by id, for their company's id and name.</param>
    /// <returns>The board.</returns>
    public static FieldBoardDto Board(DateOnly date, IReadOnlyList<FieldVisit> visits, IReadOnlyList<FieldGpsPing> pings, DateTimeOffset now,
        bool isToday, bool canManage, IReadOnlyDictionary<int, Company>? companies = null)
    {
        var employees = visits.Select(v => v.Employee).Concat(pings.Select(p => p.Employee)).Where(e => e != null)
            .GroupBy(e => e.Id).Select(g => g.First());
        var people = new List<FieldPersonDto>();
        foreach (var e in employees)
        {
            var mine = visits.Where(v => v.EmployeeId == e.Id).ToList();
            var myPings = pings.Where(p => p.EmployeeId == e.Id).ToList();
            var points = Points(mine, myPings);
            var last = points[^1];
            var open = mine.LastOrDefault(v => v.IsOpen);
            var company = companies != null && companies.TryGetValue(e.CompanyId, out var c) ? c : null;
            people.Add(new FieldPersonDto(e.Uuid, $"{e.FirstName} {e.LastName}".Trim(), e.EmployeeCode, last.At, last.Latitude, last.Longitude,
                isToday && last.At >= now.AddMinutes(-FieldLimits.OnlineWithinMinutes), open?.ClientName, mine.Count, FieldRoute.RouteKm(points),
                myPings.LastOrDefault(p => p.BatteryPercentage.HasValue)?.BatteryPercentage, company?.Uuid, company?.Name));
        }

        people = people.OrderBy(p => p.EmployeeName, StringComparer.OrdinalIgnoreCase).ToList();
        return new FieldBoardDto(date, people, people.Count(p => p.Online), people.Count(p => p.OpenVisitClient != null), visits.Count,
            people.Sum(p => p.Km), canManage);
    }
}
