namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for leave.</summary>
public static class LeaveMessages
{
    public const string Applied = "Leave application submitted successfully.";
    public const string Approved = "Leave request approved successfully.";
    public const string Rejected = "Leave request rejected.";
    public const string GiveRejectionReason = "Give a reason for rejecting, so the employee knows why.";
    public const string Cancelled = "Leave request cancelled successfully.";
    public const string RequestNotFound = "Leave request not found.";
    public const string TypeCreated = "Leave type created successfully.";
    public const string TypeUpdated = "Leave type updated successfully.";
    public const string TypeNotFound = "Leave type not found.";
    public const string InsufficientLeaveBalance = "Insufficient leave balance for this request.";
    public const string AlreadyRequestedForRange = "There is already a pending or approved leave request in this date range.";
    public const string OnlyPendingCanBeApproved = "Only pending leave requests can be approved.";
    public const string OnlyPendingCanBeRejected = "Only pending leave requests can be rejected.";
    public const string RequestAlreadyClosed = "This leave request is already closed.";
    public const string BalancesRetrieved = "Leave balances retrieved successfully.";
    public const string YouCanOnlyApplyForYour = "You can only apply for your own leave.";
    public const string YourUserAccountIsNotLinked = "Your user account is not linked to an employee record.";
    public const string LeaveCannotStartBeforeJoiningDateFormat = "Leave cannot start before the joining date ({0:yyyy-MM-dd}).";
    public const string LeaveCannotEndAfterLastWorkingFormat = "Leave cannot end after the last working day ({0:yyyy-MM-dd}).";
    public const string ThisLeaveTypeIsNoLonger = "This leave type is no longer in use.";
    public const string SelectedDatesAreAllWeeklyOffs = "The selected dates are all weekly offs or holidays.";
    public const string AvailableDaySRequestedFormat = "{0} Available: {1:0.##} day(s), requested: {2:0.##}.";
    public const string YouCannotApproveOrRejectYour = "You cannot approve or reject your own leave request.";
    public const string OnlyTheirManagerOrHr = "Only the employee's own manager or HR can decide this leave request.";
    public const string OnlyHrCanDecideNow = "This leave request is waiting for HR. Only HR can decide it now.";
    public const string YouCanOnlyCancelYourOwn = "You can only cancel your own leave requests.";
    public const string ThisLeaveHasAlreadyStartedAsk = "This leave has already started. Ask an approver to cancel it.";
    public const string DaySAreAlreadyUsedOrFormat = "{0:0.##} day(s) are already used or pending. Allocate at least that many.";
    public const string LeaveAllocationSaved = "Leave allocation saved.";
    public const string ChooseLeaveType = "Choose a leave type.";
    public const string ReasonIsRequired = "Reason is required.";
    public const string ReasonMustBe500CharactersOr = "Reason must be 500 characters or fewer.";
    public const string EndDateMustBeOnOr = "End date must be on or after start date.";
    public const string LeaveCannotCrossIntoNextYear = "Leave cannot cross into the next year. Apply separately for each year.";

    /// <summary>A leave must end within its leave year; {0} is the year's name, {1} its last day.</summary>
    public const string LeaveCannotCrossLeaveYearFormat = "Leave cannot run past the end of the leave year {0} ({1:dd MMM yyyy}). Apply separately for each year.";
    public const string HalfDayMustStartAndEnd = "A half day must start and end on the same day.";
    public const string ValidIdIsRequired = "Valid Id is required.";
    public const string ValidCompanyIDIsRequired = "Valid company ID is required.";
    public const string LeaveTypeNameIsRequired = "Leave type name is required.";
    public const string LeaveTypeCodeIsRequired = "Leave type code is required.";
    public const string AnnualQuotaCannotBeNegative = "Annual quota cannot be negative.";
    public const string AnnualQuotaCannotBeMoreThan = "Annual quota cannot be more than 366 days.";
    public const string EnterValidYear = "Enter a valid year.";
    public const string AllocatedDaysCannotBeNegative = "Allocated days cannot be negative.";
    public const string AllocatedDaysCannotBeMoreThan = "Allocated days cannot be more than 366.";
    public const string UseWholeOrHalfDays = "Use whole or half days.";
    public const string ValidLeaveTypeIDIsRequired = "Valid leave type ID is required.";
    public const string ChooseHowLeaveIsCredited = "Choose whether the leave is credited yearly or monthly.";
    public const string CarryForwardCannotBeNegative = "Carry forward cannot be negative.";
    public const string CarryForwardCannotBeMoreThan = "Carry forward cannot be more than 366 days.";
    public const string LeaveAccrualRun = "Leave credited and carried forward.";
}
