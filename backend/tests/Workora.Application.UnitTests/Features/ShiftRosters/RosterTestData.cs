using System.Reflection;
using System.Runtime.CompilerServices;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.ShiftRosters;

/// <summary>Builds entities for the roster tests.</summary>
internal static class RosterTestData
{
    public const int ActiveCompany = 5;
    public const int Branch = 3;
    public const int DayShift = 1;
    public const int NightShift = 2;

    // Thursday 10 December 2026, 08:00 in India.
    public static readonly DateTimeOffset Now = new(2026, 12, 10, 2, 30, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = new(2026, 12, 10);

    public static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (p != null)
            {
                p.SetValue(o, value);
                return;
            }
        }

        throw new InvalidOperationException(name);
    }

    public static Employee Person(int id, string first, EmploymentStatus status = EmploymentStatus.Active, DateOnly? hired = null)
    {
        var e = (Employee)RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "CompanyId", ActiveCompany);
        Set(e, "BranchId", Branch);
        Set(e, "FirstName", first);
        Set(e, "LastName", "K");
        Set(e, "EmployeeCode", $"E{id}");
        Set(e, "EmploymentStatus", status);
        Set(e, "HireDate", hired ?? new DateOnly(2020, 1, 1));
        return e;
    }

    public static Shift Shift(int id, string code)
    {
        var shift = Domain.Entities.Shift.Create(ActiveCompany, code, code, new TimeOnly(9, 0), new TimeOnly(18, 0));
        shift.Id = id;
        shift.Uuid = FakeEntityIdResolver.Uuid(id);
        return shift;
    }

    /// <summary>The shift uuids of cycle days given by shift id (null for a day off).</summary>
    public static List<Guid?> Days(params int?[] shiftIds) => shiftIds.Select(id => FakeEntityIdResolver.Uuid(id)).ToList();

    public static ShiftRoster Roster(int id, params int?[] days)
    {
        var roster = ShiftRoster.Create(ActiveCompany, $"Roster {id}", null, days);
        roster.Id = id;
        return roster;
    }

    public static EmployeeRoster OnRoster(int id, int employeeId, ShiftRoster roster, DateOnly start, int startDayIndex = 0)
    {
        var employeeRoster = EmployeeRoster.Create(ActiveCompany, employeeId, roster.Id, start, startDayIndex);
        employeeRoster.Id = id;
        Set(employeeRoster, "ShiftRoster", roster);
        return employeeRoster;
    }
}
