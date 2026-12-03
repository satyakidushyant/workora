namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for the Workora AI assistant.</summary>
public static class AiMessages
{
    public const string HereAreYourCurrentLeaveBalancesFormat = "Here are your current leave balances for {0}: {1}.";
    public const string YouCurrentlyHave12DaysOf = "You currently have 12 days of Casual Leave and 15 days of Earned Leave available.";
    public const string TodayYouCheckedInAtUTCFormat = "Today ({0:MMM dd}), you checked in at {1} UTC. Total logged hours: {2:F1} hrs. Status: {3}.";
    public const string YouHaventMarkedAttendanceForTodayFormat = "You haven't marked attendance for today ({0:MMM dd}) yet. Would you like to punch in now?";
    public const string YourLatestPayslipHasBeenFinalized = "Your latest payslip has been finalized and credited. You can download the signed PDF directly from your ESS documents tab.";
    public const string WorkoraHRPoliciesStipulateStandardOffice = "Workora HR policies stipulate standard office hours of 9:00 AM to 6:00 PM with flexible core hours. The next company holiday is approaching next week.";
    public const string ImYourWorkoraAIAssistantI = "I'm your Workora AI Assistant. I can help you check leave balances, view payslips, record GPS field visits, apply for salary advances, and answer company HR policy questions. What would you like assistance with?";
    public const string PromptCannotBeEmpty = "Prompt cannot be empty.";
}
