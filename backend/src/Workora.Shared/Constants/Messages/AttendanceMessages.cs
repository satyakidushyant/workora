namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for attendance.</summary>
public static class AttendanceMessages
{
    public const string CheckedIn = "Attendance check-in recorded successfully.";
    public const string CheckedOut = "Attendance check-out recorded successfully.";
    public const string CheckedOutHalfDayFormat = "Checked out after {0} hours, fewer than the {1} hours of a full day: today counts as a half day.";
    public const string CheckedOutAbsentFormat = "Checked out after {0} hours, fewer than the {1} hours of a half day: today counts as absent.";
    public const string NotFound = "Attendance record not found.";
    public const string CorrectionRequested = "Attendance correction requested successfully.";
    public const string CorrectionApproved = "Attendance correction approved successfully.";
    public const string CorrectionRejected = "Attendance correction rejected.";
    public const string CorrectionWithdrawn = "Correction request withdrawn.";
    public const string OnlyPendingCorrectionCanBeWithdrawn = "Only a correction still waiting for approval can be withdrawn.";
    public const string GiveRejectionReason = "Give a reason for rejecting, so the employee knows why.";
    public const string CorrectionNotFound = "Attendance correction not found.";
    public const string BulkImported = "Attendance bulk records imported successfully.";
    public const string AlreadyCheckedIn = "You have already checked in today.";
    public const string MustCheckInFirst = "You must check in first before checking out.";
    public const string BiometricPunchesIngested = "Biometric punches ingested successfully.";
    public const string LiveAttendanceStatusRetrieved = "Live attendance status retrieved successfully.";
    public const string ThisRequestHasAlreadyBeenDecided = "This request has already been decided.";
    public const string CorrectedCheckOutWouldBeBefore = "The corrected check-out would be before the check-in.";
    public const string YouCanCheckInFromYourFormat = "You can check in from your joining date ({0:yyyy-MM-dd}).";
    public const string YourEmploymentHasEnded = "Your employment has ended.";
    public const string ChooseDateRangeOfUpTo = "Choose a date range of up to one year.";
    public const string ChooseCompany = "Choose a company.";
    public const string ChooseDate = "Choose a date.";
    public const string ChooseValidMonth = "Choose a valid month.";
    public const string EmployeeJoinedOnFormat = "The employee joined on {0:yyyy-MM-dd}.";
    public const string EmployeesLastWorkingDayWasFormat = "The employee's last working day was {0:yyyy-MM-dd}.";
    public const string AttendanceSaved = "Attendance saved.";
    public const string CorrectionForThisDayIsAlready = "A correction for this day is already waiting for a decision.";
    public const string ValidIdIsRequired = "Valid Id is required.";
    public const string AtLeastOneAttendanceRecordMust = "At least one attendance record must be provided.";
    public const string ChooseEmployee = "Choose an employee.";
    public const string ChooseStatus = "Choose a status.";
    public const string AttendanceCannotBeMarkedForFuture = "Attendance cannot be marked for a future day.";
    public const string EnterCheckInTime = "Enter the check-in time.";
    public const string LeaveTimesEmptyForThisStatus = "Leave the times empty for this status.";
    public const string CheckInMustBeOnAttendance = "The check-in must be on the attendance day.";
    public const string CheckOutMustBeAfterCheck = "Check-out must be after check-in.";
    public const string WorkingDayCannotBeLongerThan = "A working day cannot be longer than 24 hours.";
    public const string BiometricPunchBatchCannotBeEmpty = "Biometric punch batch cannot be empty.";
    public const string ValidAttendanceRecordIDIsRequired = "Valid attendance record ID is required.";
    public const string ReasonForCorrectionIsRequired = "Reason for correction is required.";
    public const string EnterCorrectCheckInOrCheck = "Enter the correct check-in or check-out time.";
    public const string CorrectionSentToHr = "Approved. The correction now waits for HR.";
    public const string CorrectionActionNotAllowed = "Only the employee's manager or HR can decide this correction.";
    public const string RemarksTooLong = "Keep the note to 500 characters.";
    public const string CalendarYearRangeFormat = "Choose a year from {0} to {1}.";
    public const string CalendarMonthRange = "Choose a month from 1 to 12.";
}
