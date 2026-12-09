using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// Who sees where colleagues checked in and their selfies (FR-17.1). Employees can see the attendance register, but the places
/// and selfies of others are for HR and managers (those who manage or approve attendance) only; everyone sees their own.
/// </summary>
public static class PunchPrivacy
{
    /// <summary>True when the caller may see other people's check-in places and selfies.</summary>
    public static bool SeesOthers(ICurrentUserService user) =>
        user.HasPermission(PolicyNames.Attendance.Manage) || user.HasPermission(PolicyNames.Attendance.Approve);

    /// <summary>Removes the places and selfie flags from a record.</summary>
    public static void Hide(AttendanceRecordDto d)
    {
        d.CheckInLatitude = d.CheckInLongitude = d.CheckOutLatitude = d.CheckOutLongitude = null;
        d.CheckInDistanceMeters = d.CheckOutDistanceMeters = null;
        d.HasCheckInSelfie = d.HasCheckOutSelfie = false;
    }

    /// <summary>Removes the places and selfie flags from a register row.</summary>
    public static void Hide(DailyAttendanceRowDto d)
    {
        d.CheckInLatitude = d.CheckInLongitude = d.CheckOutLatitude = d.CheckOutLongitude = null;
        d.CheckInDistanceMeters = d.CheckOutDistanceMeters = null;
        d.HasCheckInSelfie = d.HasCheckOutSelfie = false;
    }
}
