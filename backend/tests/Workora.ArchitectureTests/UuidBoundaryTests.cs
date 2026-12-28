using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using MediatR;
using Workora.API.Controllers.v1;
using Workora.Application.Common.Auditing;
using Workora.Application.Features.Assets.DTOs;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Application.Features.AuditLogs.DTOs;
using Workora.Application.Features.Branches.DTOs;
using Workora.Application.Features.Companies.DTOs;
using Workora.Application.Features.Broadcasts.DTOs;
using Workora.Application.Features.CompanyMoves.DTOs;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Departments.DTOs;
using Workora.Application.Features.Designations.DTOs;
using Workora.Application.Features.Documents.DTOs;
using Workora.Application.Features.Emails.DTOs;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Exits.DTOs;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FinancialYears.DTOs;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Notifications.DTOs;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Application.Features.OrgChart.DTOs;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Application.Features.Payheads.DTOs;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Performance.DTOs;
using Workora.Application.Features.Permissions.DTOs;
using Workora.Application.Features.Policies.DTOs;
using Workora.Application.Features.Push.DTOs;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Roles.DTOs;
using Workora.Application.Features.SalaryRevisions.DTOs;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Application.Features.TextMessages.DTOs;
using Workora.Application.Features.Training.DTOs;
using Workora.Application.Features.Users.DTOs;
using Workora.Domain.Common;
using Workora.Persistence.Services;

namespace Workora.ArchitectureTests;

/// <summary>
/// Only uuids appear in URLs, payloads and query strings; the int keys never leave the API (FR-AC.17, FR-04.10). The rules cover every
/// route, action, request and response, so a new module is checked without being listed here.
/// </summary>
public class UuidBoundaryTests
{
    /// <summary>The entities the audit trail must be able to name by uuid, beside those found in the model.</summary>
    private static readonly string[] UuidEntities =
        { "Company", "Branch", "Department", "Designation", "Holiday", "FinancialYear", "Shift", "WeeklyOffPolicy",
          "Employee", "User", "Role", "Document", "Permission",
          "AttendanceRecord", "AttendanceCorrection", "AttendanceDevice", "AttendancePunch", "QrPoint",
          "LeaveType", "LeaveRequest", "LeaveApproval", "LeaveBalance", "LeaveEncashment",
          "EmployeeShiftAssignment", "ShiftRoster", "EmployeeRoster", "ShiftSwap", "OvertimeRequest", "FieldVisit", "FieldVisitFile",
          "PayrollRun", "PayrollApprovalLevel", "PayrollRunApproval", "Payslip", "PayslipItem", "Payhead", "SalaryStructure", "SalaryComponent",
          "EmployeeSalaryAssignment", "SalaryRevision", "SalaryArrear", "LoanRecord", "LoanEmiSchedule", "ExpenseClaim", "TaxDeclaration",
          "TaxDeclarationProof",
          "Asset", "AssetAssignment", "AssetRepair", "EmployeeExit", "EmployeeExitItem", "HelpdeskTicket", "HelpdeskTicketComment", "TaskItem", "TaskComment",
          "OnboardingChecklist", "Onboarding", "OnboardingItem", "PerformanceCycle", "Appraisal", "Goal", "Policy", "PolicyVersion", "PolicyAcknowledgment",
          "TrainingProgram", "TrainingEnrollment", "JobPosting", "Candidate", "CandidateNote", "Interview", "JobOffer",
          "Announcement", "EmailTemplate", "SavedReport", "SystemSetting", "UserCompanyAccess", "AuditArchive" };

    /// <summary>DTOs whose own <c>Id</c> is the id of one of those entities.</summary>
    private static readonly Type[] EntityDtos =
    {
        typeof(CompanyDto), typeof(BranchDto), typeof(DepartmentDto), typeof(DepartmentDetailDto), typeof(DesignationDto), typeof(HolidayDto),
        typeof(FinancialYearDto), typeof(ShiftDto), typeof(WeeklyOffPolicyDto), typeof(WeeklyOffPolicyBranchDto), typeof(OrgChartCompanyDto),
        typeof(OrgChartDepartmentDto), typeof(ConsolidatedCompanyDto), typeof(MoveRefDto), typeof(MoveDesignationDto),
        typeof(EmployeeDto), typeof(EmployeeDetailDto), typeof(EmergencyContactDto), typeof(BankDetailDto), typeof(EmploymentHistoryDto),
        typeof(OrgChartNodeDto), typeof(OrgChartPersonDto), typeof(UserDto), typeof(UserDetailDto), typeof(AuditUserDto), typeof(RoleDto),
        typeof(RoleDetailDto), typeof(PayrollApproverRoleDto), typeof(PermissionDto), typeof(DocumentDto),
        typeof(AttendanceRecordDto), typeof(AttendanceCorrectionDto), typeof(AttendanceDeviceDto), typeof(AttendancePunchDto),
        typeof(LeaveTypeDto), typeof(LeaveRequestDto), typeof(LeaveApprovalDto), typeof(LeaveEncashmentDto), typeof(RecentLeaveDto),
        typeof(ShiftAssignmentDto), typeof(RosterEmployeeDto), typeof(ShiftSwapDto), typeof(OvertimeRequestDto), typeof(OvertimeRegisterLineDto),
        typeof(FieldVisitDto), typeof(FieldVisitFileDto), typeof(UpcomingLeaveDto),
        typeof(PayrollRunDto), typeof(PayrollRunDetailDto), typeof(PayslipDto), typeof(PayslipItemDto), typeof(SalaryStructureDto), typeof(SalaryComponentDto),
        typeof(EmployeeSalaryAssignmentDto), typeof(PayheadDto), typeof(SalaryRevisionDto), typeof(SalaryStructureOptionDto), typeof(LoanDto),
        typeof(ExpenseClaimDto), typeof(TravelClaimDto), typeof(TaxDeclarationDto), typeof(TaxProofDto), typeof(MyLatestPayslipDto),
        typeof(AssetDto), typeof(AssetAssignmentDto), typeof(AssetRepairDto), typeof(ExitDto), typeof(ExitItemDto), typeof(TicketDto), typeof(TicketCommentDto),
        typeof(TaskDto), typeof(TaskCommentDto), typeof(ChecklistItemDto), typeof(OnboardingDto), typeof(OnboardingItemDto), typeof(CycleDto),
        typeof(AppraisalDto), typeof(GoalDto), typeof(PolicyDetailDto), typeof(PolicyListItemDto), typeof(PolicyVersionDto), typeof(PolicyVersionSummaryDto),
        typeof(TrainingProgramDto), typeof(TrainingEnrollmentDto), typeof(JobDto), typeof(CandidateDto), typeof(CandidateNoteDto), typeof(InterviewDto), typeof(OfferDto),
        typeof(AuditLogDto), typeof(SignInDto), typeof(AuditArchiveDto), typeof(RecentActivityDto), typeof(OutboundEmailDto), typeof(OutboundSmsDto),
        typeof(NotificationDto), typeof(PushDeviceDto), typeof(SavedReportDto), typeof(BroadcastDto)
    };

    private static readonly Assembly ApiAssembly = typeof(BranchesController).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(BranchDto).Assembly;

    private static bool IsIntLike(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(int) || t == typeof(long)) return true;
        if (t.IsArray) return IsIntLike(t.GetElementType()!);
        var enumerable = t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? t
            : t.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return t != typeof(string) && enumerable != null && IsIntLike(enumerable.GetGenericArguments()[0]);
    }

    private static IEnumerable<Type> BoundaryTypes() =>
        ApplicationAssembly.GetTypes()
            .Where(t => t.IsPublic && (t.Namespace ?? "").Split('.').Any(p => p is "DTOs" or "Commands" or "Queries")
                || typeof(IBaseRequest).IsAssignableFrom(t))
            .Concat(ApiAssembly.GetTypes().Where(t => t.IsPublic && t.Namespace == "Workora.API.Models"))
            .Where(t => !t.IsAbstract || t.IsInterface)
            .Concat(ReachableFromActions())
            .Distinct();

    /// <summary>Every Workora type an action returns or takes, however deep, whatever its namespace.</summary>
    private static HashSet<Type> ReachableFromActions()
    {
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>(Actions().SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)));
        while (queue.TryDequeue(out var type))
        {
            if (type.HasElementType) queue.Enqueue(type.GetElementType()!);
            foreach (var argument in type.GetGenericArguments()) queue.Enqueue(argument);
            if (type.IsEnum || type.Namespace?.StartsWith("Workora", StringComparison.Ordinal) != true || !seen.Add(type)) continue;
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)) queue.Enqueue(property.PropertyType);
        }

        return seen;
    }

    private static IEnumerable<MethodInfo> Actions() =>
        ApiAssembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));

    [Fact]
    public void The_converted_entities_dtos_have_uuid_ids()
    {
        EntityDtos.Where(t => t.GetProperty("Id")?.PropertyType != typeof(Guid)).Select(t => t.Name).Should().BeEmpty();
    }

    [Fact]
    public void The_converted_entities_dtos_have_no_second_uuid()
    {
        EntityDtos.Where(t => t.GetProperty("Uuid") != null).Select(t => t.Name).Should().BeEmpty("the id is the uuid");
    }

    [Fact]
    public void The_audit_trail_knows_every_converted_entity()
    {
        using var context = TenancyArchitectureTests.CreateContext();
        var records = new AuditRecordIds(context);

        records.Records.Should().Contain(UuidEntities, "the trail stores keys, and the API must turn them into uuids");
        records.ReferenceOf("Employee", "ManagerId").Should().Be("Employee");
        records.ReferenceOf("Employee", "DepartmentId").Should().Be("Department");
        records.ReferenceOf("LeaveApproval", "ApproverEmployeeId").Should().Be("Employee");
        records.ReferenceOf("PayrollRun", "ApprovedBy").Should().Be("User");
        records.ReferenceOf("UserRole", "RoleId").Should().Be("Role");
        records.ReferenceOf("LeaveRequest", "LeaveTypeId").Should().Be("LeaveType");
        records.ReferenceOf("AttendanceRecord", "CheckInQrPointId").Should().Be("QrPoint");
        records.ReferenceOf("OvertimeRequest", "PayrollRunId").Should().Be("PayrollRun");
        records.ReferenceOf("ExpenseClaim", "PayrollRunId").Should().Be("PayrollRun");
        records.ReferenceOf("LoanEmiSchedule", "PayrollRunId").Should().Be("PayrollRun");
        records.ReferenceOf("Appraisal", "CycleId").Should().Be("PerformanceCycle");
        records.ReferenceOf("JobOffer", "CandidateId").Should().Be("Candidate");
        records.ReferenceOf("AssetRepair", "AssetId").Should().Be("Asset");
        records.ReferenceOf("Employee", "FirstName").Should().BeNull();
        records.ReferenceOf("Nothing", "ManagerId").Should().BeNull();
    }

    [Fact]
    public void The_audit_lookup_stays_inside_the_tenant()
    {
        using var context = TenancyArchitectureTests.CreateContext();
        var rows = typeof(AuditRecordIds).GetMethod("Rows", BindingFlags.NonPublic | BindingFlags.Static)!;
        var types = context.Model.GetEntityTypes().Select(t => t.ClrType).Where(t => new AuditRecordIds(context).Records.Contains(t.Name)).ToList();
        types.Should().HaveCountGreaterThan(UuidEntities.Length - 1);

        foreach (var type in types.Where(t => t.Name is not ("User" or "Permission")))
        {
            var sql = ((IQueryable)rows.MakeGenericMethod(type).Invoke(null, [context])!).ToQueryString();
            var where = sql[sql.IndexOf("WHERE", StringComparison.Ordinal)..];
            where.Should().Contain("TenantFilter", "{0} of another organization must not be found", type.Name);
            where.Should().NotContain("is_deleted", "the trail also shows deleted {0} records", type.Name);
        }
    }

    /// <summary>Any name that says "this is an id": <c>Id</c>, <c>TenantId</c>, <c>EmployeeIds</c>, <c>ApprovedBy</c>, <c>AssignedTo</c>.</summary>
    private static readonly Regex AnyIdName = new("(?:^|[a-z0-9])(?:Ids?)$|[a-z](?:By|To)(?:Ids?)?$", RegexOptions.Compiled);

    /// <summary>Rows the metrics are added up from. They live beside the DTOs but no action returns them.</summary>
    private static readonly string[] InternalRows = { "PlatformTenantRow", "PlatformSubscriptionRow", "PlatformOverrideRow" };

    private static IEnumerable<string> RouteTemplates(MemberInfo member) =>
        member.GetCustomAttributes<HttpMethodAttribute>().Select(a => a.Template).Concat(member.GetCustomAttributes<RouteAttribute>().Select(r => r.Template))
            .OfType<string>();

    [Fact]
    public void No_route_of_the_api_takes_a_number_id()
    {
        var offenders = Actions()
            .SelectMany(m => RouteTemplates(m).Concat(RouteTemplates(m.DeclaringType!)).Select(t => (Where: $"{m.DeclaringType!.Name}.{m.Name}", Template: t)))
            .Where(x => Regex.IsMatch(x.Template, @"\{(?:id|\w*Id):(?:int|long)", RegexOptions.IgnoreCase))
            .Select(x => $"{x.Where}: {x.Template}").Distinct();

        offenders.Should().BeEmpty("every id in an address is a uuid (FR-AC.17)");
    }

    [Fact]
    public void No_action_of_the_api_takes_a_number_id()
    {
        var offenders = Actions()
            .SelectMany(m => m.GetParameters().Select(p => (Where: $"{m.DeclaringType!.Name}.{m.Name}", Parameter: p)))
            .Where(x => IsIntLike(x.Parameter.ParameterType) && AnyIdName.IsMatch(Pascal(x.Parameter.Name!)))
            .Select(x => $"{x.Where}({x.Parameter.Name})");

        offenders.Should().BeEmpty("ids come in as uuids (FR-AC.17)");
    }

    [Fact]
    public void Nothing_that_enters_or_leaves_the_api_has_a_number_id()
    {
        var offenders = BoundaryTypes().Where(t => !InternalRows.Contains(t.Name))
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => (Type: t, Property: p)))
            .Where(x => IsIntLike(x.Property.PropertyType) && AnyIdName.IsMatch(x.Property.Name))
            .Select(x => $"{x.Type.FullName}.{x.Property.Name}");

        offenders.Should().BeEmpty("ids go out as uuids (FR-AC.17)");
        ReachableFromActions().Select(t => t.Name).Should().NotContain(InternalRows, "they hold keys, so no action may return them");
    }

    [Fact]
    public void The_audit_trail_has_a_uuid_for_every_key_it_can_store()
    {
        using var context = TenancyArchitectureTests.CreateContext();
        var records = new AuditRecordIds(context);
        var audited = context.Model.GetEntityTypes().Where(t => !t.IsOwned() && !AuditRules.SkippedRecords.Contains(t.ClrType.Name)).ToList();
        audited.Should().HaveCountGreaterThan(80);

        audited.Where(t => typeof(ITenantEntity).IsAssignableFrom(t.ClrType) && typeof(BaseEntity).IsAssignableFrom(t.ClrType))
            .Select(t => t.ClrType.Name).Except(records.Records).Should().BeEmpty("their history could not be opened by uuid");

        audited.SelectMany(t => t.GetProperties()
                .Where(p => !p.IsPrimaryKey() && IsIntLike(p.ClrType) && !AuditRules.IsNoise(t.ClrType.Name, p.Name))
                .Where(p => p.IsForeignKey() || AnyIdName.IsMatch(p.Name))
                .Where(p => records.ReferenceOf(t.ClrType.Name, p.Name) == null)
                .Select(p => $"{t.ClrType.Name}.{p.Name}"))
            .Should().BeEmpty("the trail would show the number");
    }

    [Fact]
    public void The_guard_sees_the_types_it_should()
    {
        // A guard that scans nothing passes for the wrong reason.
        BoundaryTypes().Should().Contain(new[] { typeof(BranchDto), typeof(PayrollRunDto) });
        foreach (var name in new[] { "Id", "Ids", "TenantId", "NotificationId", "EmployeeIds", "ApprovedBy", "AssignedTo", "RaisedById" })
        {
            AnyIdName.IsMatch(name).Should().BeTrue(name);
        }

        foreach (var name in new[] { "Headcount", "Paid", "Valid", "Month", "Total", "PageNumber" })
        {
            AnyIdName.IsMatch(name).Should().BeFalse(name);
        }

        IsIntLike(typeof(long?)).Should().BeTrue();

        IsIntLike(typeof(IReadOnlyList<int?>)).Should().BeTrue();
        IsIntLike(typeof(Guid?)).Should().BeFalse();
    }

    private static string Pascal(string name) => char.ToUpperInvariant(name[0]) + name[1..];
}
