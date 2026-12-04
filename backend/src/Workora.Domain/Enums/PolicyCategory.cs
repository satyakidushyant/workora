namespace Workora.Domain.Enums;

/// <summary>What a policy is about.</summary>
public enum PolicyCategory
{
    /// <summary>Hiring, conduct at work, people matters.</summary>
    People = 1,

    /// <summary>Leave, attendance, working hours.</summary>
    LeaveAndAttendance = 2,

    /// <summary>Code of conduct, ethics, harassment.</summary>
    Conduct = 3,

    /// <summary>IT, data and information security.</summary>
    ItAndSecurity = 4,

    /// <summary>Health and safety.</summary>
    HealthAndSafety = 5,

    /// <summary>Travel and expenses.</summary>
    TravelAndExpenses = 6,

    /// <summary>Pay and benefits.</summary>
    PayAndBenefits = 7,

    /// <summary>Anything else.</summary>
    Other = 8
}
