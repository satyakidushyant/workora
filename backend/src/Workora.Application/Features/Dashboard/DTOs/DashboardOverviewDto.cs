using Workora.Domain.Enums;

namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>The organization dashboard (FR-AC.11): the active company's figures and, for the owner, the whole organization.</summary>
public sealed record DashboardOverviewDto(CompanyKpisDto Company, OrganizationSummaryDto? Organization);

/// <summary>Requests waiting for a decision, by kind.</summary>
public sealed record PendingApprovalsDto(int Leave, int Expenses, int Loans, int Overtime, int Corrections, int Declarations, int Total);

/// <summary>The latest payroll run of a company that was not cancelled.</summary>
public sealed record PayrollStandingDto(int Year, int Month, PayrollStatus Status);

/// <summary>The active company's figures.</summary>
public sealed record CompanyKpisDto(
    string CompanyName,
    int Headcount,
    int PresentToday,
    int OnLeaveToday,
    decimal? AttendanceRate,
    PayrollStandingDto? Payroll,
    PendingApprovalsDto Pending,
    int OpenJobs,
    int Openings);

/// <summary>One company in the organization summary.</summary>
public sealed record CompanyRowDto(Guid Uuid, string Name, bool IsActive, bool IsCurrent, int Headcount, int PresentToday, decimal? AttendanceRate,
    int PendingApprovals, PayrollStandingDto? Payroll);

/// <summary>The whole organization, for its owner: seats and companies against the plan, and each company's figures.</summary>
public sealed record OrganizationSummaryDto(
    int SeatsUsed,
    int? SeatLimit,
    int CompaniesUsed,
    int? CompanyLimit,
    int Headcount,
    int PresentToday,
    int PendingApprovals,
    IReadOnlyList<CompanyRowDto> Companies);
