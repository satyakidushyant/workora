using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Persistence.Security;

namespace Workora.Persistence;

/// <summary>
/// The main Entity Framework Core database context.
/// </summary>
public partial class AppDbContext : DbContext, IUnitOfWork
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppDbContext"/> class.
    /// </summary>
    /// <param name="options">The context options.</param>
    /// <param name="tenantContext">The tenant scope used by the global query filters.</param>
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext) : base(options)
    {
        _tenantContext = tenantContext;
        _cipher = FieldEncryptionOptions.CipherOf(options);
    }

    private readonly ITenantContext _tenantContext;

    private readonly FieldCipher _cipher;

    // ---- Values read by the query filters. EF Core re-evaluates them for every query on this context instance. ----

    /// <summary>Gets a value indicating whether tenant filters are bypassed for this scope.</summary>
    internal bool BypassTenantFilter => _tenantContext.BypassTenantFilter;

    /// <summary>Gets the current tenant id, or null.</summary>
    internal int? CurrentTenantId => _tenantContext.TenantId;

    /// <summary>Gets the companies the caller may access.</summary>
    internal int[] CurrentCompanyIds => _tenantContext.AllowedCompanyIds as int[] ?? _tenantContext.AllowedCompanyIds.ToArray();

    /// <summary>
    /// Gets or sets the Tenants (organizations) table.
    /// </summary>
    public DbSet<Tenant> Tenants { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Users table.
    /// </summary>
    public DbSet<User> Users { get; set; } = null!;

    /// <summary>
    /// Gets or sets the RefreshTokens table.
    /// </summary>
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;

    /// <summary>
    /// Gets or sets the SupportHandoffs table: one-time codes from the admin app to the portal (FR-AC.5).
    /// </summary>
    public DbSet<SupportHandoff> SupportHandoffs { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PasswordResetTokens table.
    /// </summary>
    public DbSet<PasswordResetToken> PasswordResetTokens { get; set; } = null!;

    /// <summary>
    /// Gets or sets the LoginAuditLogs table.
    /// </summary>
    public DbSet<LoginAuditLog> LoginAuditLogs { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Roles table.
    /// </summary>
    public DbSet<Role> Roles { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Permissions table.
    /// </summary>
    public DbSet<Permission> Permissions { get; set; } = null!;

    /// <summary>
    /// Gets or sets the UserRoles table.
    /// </summary>
    public DbSet<UserRole> UserRoles { get; set; } = null!;

    /// <summary>
    /// Gets or sets the users' company access grants.
    /// </summary>
    public DbSet<UserCompanyAccess> UserCompanyAccesses { get; set; } = null!;

    /// <summary>
    /// Gets or sets the RolePermissions table.
    /// </summary>
    public DbSet<RolePermission> RolePermissions { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Companies table.
    /// </summary>
    public DbSet<Company> Companies { get; set; } = null!;

    /// <summary>
    /// Gets or sets the SubscriptionPlans table.
    /// </summary>
    public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PlanModules table.
    /// </summary>
    public DbSet<PlanModule> PlanModules { get; set; } = null!;

    /// <summary>
    /// Gets or sets the TenantSubscriptions table.
    /// </summary>
    public DbSet<TenantSubscription> TenantSubscriptions { get; set; } = null!;

    /// <summary>
    /// Gets or sets the TenantModuleOverrides table.
    /// </summary>
    public DbSet<TenantModuleOverride> TenantModuleOverrides { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Branches table.
    /// </summary>
    public DbSet<Branch> Branches { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Departments table.
    /// </summary>
    public DbSet<Department> Departments { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Designations table.
    /// </summary>
    public DbSet<Designation> Designations { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Employees table.
    /// </summary>
    public DbSet<Employee> Employees { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmployeeEmploymentHistory table.
    /// </summary>
    public DbSet<EmployeeEmploymentHistory> EmployeeEmploymentHistory { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmployeeEmergencyContacts table.
    /// </summary>
    public DbSet<EmployeeEmergencyContact> EmployeeEmergencyContacts { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmployeeBankDetails table.
    /// </summary>
    public DbSet<EmployeeBankDetail> EmployeeBankDetails { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Shifts table.
    /// </summary>
    public DbSet<Shift> Shifts { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmployeeShiftAssignments table.
    /// </summary>
    public DbSet<EmployeeShiftAssignment> EmployeeShiftAssignments { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Holidays table.
    /// </summary>
    public DbSet<Holiday> Holidays { get; set; } = null!;

    /// <summary>
    /// Gets or sets the AttendanceRecords table.
    /// </summary>
    public DbSet<AttendanceRecord> AttendanceRecords { get; set; } = null!;

    /// <summary>
    /// Gets or sets the AttendanceCorrections table.
    /// </summary>
    public DbSet<AttendanceCorrection> AttendanceCorrections { get; set; } = null!;

    /// <summary>
    /// Gets or sets the LeaveTypes table.
    /// </summary>
    public DbSet<LeaveType> LeaveTypes { get; set; } = null!;

    /// <summary>
    /// Gets or sets the LeaveRequests table.
    /// </summary>
    public DbSet<LeaveRequest> LeaveRequests { get; set; } = null!;

    /// <summary>
    /// Gets or sets the LeaveBalances table.
    /// </summary>
    public DbSet<LeaveBalance> LeaveBalances { get; set; } = null!;

    /// <summary>
    /// Gets or sets the LeaveApprovals table.
    /// </summary>
    public DbSet<LeaveApproval> LeaveApprovals { get; set; } = null!;

    /// <summary>
    /// Gets or sets the SalaryStructures table.
    /// </summary>
    public DbSet<SalaryStructure> SalaryStructures { get; set; } = null!;

    /// <summary>
    /// Gets or sets the SalaryComponents table.
    /// </summary>
    public DbSet<SalaryComponent> SalaryComponents { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmployeeSalaryAssignments table.
    /// </summary>
    public DbSet<EmployeeSalaryAssignment> EmployeeSalaryAssignments { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PayrollRuns table.
    /// </summary>
    public DbSet<PayrollRun> PayrollRuns { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Payslips table.
    /// </summary>
    public DbSet<Payslip> Payslips { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PayslipItems table.
    /// </summary>
    public DbSet<PayslipItem> PayslipItems { get; set; } = null!;

    /// <summary>
    /// Gets or sets the TaxDeclarations table.
    /// </summary>
    public DbSet<TaxDeclaration> TaxDeclarations { get; set; } = null!;

    /// <summary>
    /// Gets or sets the TaxDeclarationProofs table.
    /// </summary>
    public DbSet<TaxDeclarationProof> TaxDeclarationProofs { get; set; } = null!;

    /// <summary>
    /// Gets or sets the JobPostings table.
    /// </summary>
    public DbSet<JobPosting> JobPostings { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Candidates table.
    /// </summary>
    public DbSet<Candidate> Candidates { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Interviews table.
    /// </summary>
    public DbSet<Interview> Interviews { get; set; } = null!;

    /// <summary>
    /// Gets or sets the JobOffers table.
    /// </summary>
    public DbSet<JobOffer> JobOffers { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Appraisals table.
    /// </summary>
    public DbSet<Appraisal> Appraisals { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Goals table.
    /// </summary>
    public DbSet<Goal> Goals { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PerformanceCycles table.
    /// </summary>
    public DbSet<PerformanceCycle> PerformanceCycles { get; set; } = null!;

    /// <summary>
    /// Gets or sets the TrainingPrograms table.
    /// </summary>
    public DbSet<TrainingProgram> TrainingPrograms { get; set; } = null!;

    /// <summary>
    /// Gets or sets the TrainingEnrollments table.
    /// </summary>
    public DbSet<TrainingEnrollment> TrainingEnrollments { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Assets table.
    /// </summary>
    public DbSet<Asset> Assets { get; set; } = null!;

    /// <summary>
    /// Gets or sets the AssetAssignments table.
    /// </summary>
    public DbSet<AssetAssignment> AssetAssignments { get; set; } = null!;

    /// <summary>
    /// Gets or sets the AssetRepairs table.
    /// </summary>
    public DbSet<AssetRepair> AssetRepairs { get; set; } = null!;

    /// <summary>
    /// Gets or sets the LeaveEncashments table.
    /// </summary>
    public DbSet<LeaveEncashment> LeaveEncashments { get; set; } = null!;

    /// <summary>
    /// Gets or sets the SalaryArrears table.
    /// </summary>
    public DbSet<SalaryArrear> SalaryArrears { get; set; } = null!;

    /// <summary>
    /// Gets or sets the SavedReports table.
    /// </summary>
    public DbSet<SavedReport> SavedReports { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Documents table.
    /// </summary>
    public DbSet<Document> Documents { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Policies table.
    /// </summary>
    public DbSet<Policy> Policies { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PolicyAcknowledgments table.
    /// </summary>
    public DbSet<PolicyAcknowledgment> PolicyAcknowledgments { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PolicyVersions table.
    /// </summary>
    public DbSet<PolicyVersion> PolicyVersions { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Notifications table.
    /// </summary>
    public DbSet<Notification> Notifications { get; set; } = null!;

    /// <summary>
    /// Gets or sets the SystemSettings table.
    /// </summary>
    public DbSet<SystemSetting> SystemSettings { get; set; } = null!;

    /// <summary>
    /// Gets or sets the platform defaults of the company settings.
    /// </summary>
    public DbSet<PlatformSetting> PlatformSettings { get; set; } = null!;

    /// <summary>
    /// Gets or sets the AuditLogs table.
    /// </summary>
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;

    /// <summary>
    /// Gets or sets the archived months of audit trail and sign-ins.
    /// </summary>
    public DbSet<AuditArchive> AuditArchives { get; set; } = null!;

    /// <summary>Gets or sets the reminders already sent.</summary>
    public DbSet<SentReminder> SentReminders { get; set; } = null!;

    /// <summary>
    /// Gets or sets the LoanRecords table.
    /// </summary>
    public DbSet<LoanRecord> LoanRecords { get; set; } = null!;

    /// <summary>
    /// Gets or sets the LoanEmiSchedules table.
    /// </summary>
    public DbSet<LoanEmiSchedule> LoanEmiSchedules { get; set; } = null!;

    /// <summary>
    /// Gets or sets the ExpenseClaims table.
    /// </summary>
    public DbSet<ExpenseClaim> ExpenseClaims { get; set; } = null!;

    /// <summary>
    /// Gets or sets the FieldVisits table.
    /// </summary>
    public DbSet<FieldVisit> FieldVisits { get; set; } = null!;

    /// <summary>
    /// Gets or sets the FieldGpsPings table.
    /// </summary>
    public DbSet<FieldGpsPing> FieldGpsPings { get; set; } = null!;

    /// <summary>
    /// Gets or sets the FieldVisitFiles table.
    /// </summary>
    public DbSet<FieldVisitFile> FieldVisitFiles { get; set; } = null!;

    /// <summary>
    /// Gets or sets the OutboundEmails table.
    /// </summary>
    public DbSet<OutboundEmail> OutboundEmails { get; set; } = null!;

    /// <summary>
    /// Gets or sets the OutboundSms table (FR-37.2).
    /// </summary>
    public DbSet<OutboundSms> OutboundSms { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PushSubscriptions table (FR-37.2).
    /// </summary>
    public DbSet<PushSubscription> PushSubscriptions { get; set; } = null!;
    public DbSet<AttendanceDevice> AttendanceDevices { get; set; } = null!;
    public DbSet<AttendancePunch> AttendancePunches { get; set; } = null!;

    /// <summary>
    /// Gets or sets the QrPoints table (FR-17.6).
    /// </summary>
    public DbSet<QrPoint> QrPoints { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Announcements table.
    /// </summary>
    public DbSet<Announcement> Announcements { get; set; } = null!;

    /// <summary>
    /// Gets or sets the PlatformBroadcasts table (platform data, FR-37.5).
    /// </summary>
    public DbSet<PlatformBroadcast> PlatformBroadcasts { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmailTemplates table.
    /// </summary>
    public DbSet<EmailTemplate> EmailTemplates { get; set; } = null!;

    /// <summary>
    /// Gets or sets the TaskItems table.
    /// </summary>
    public DbSet<TaskItem> TaskItems { get; set; } = null!;

    /// <summary>
    /// Gets or sets the HelpdeskTickets table.
    /// </summary>
    public DbSet<HelpdeskTicket> HelpdeskTickets { get; set; } = null!;

    /// <summary>
    /// Gets or sets the HelpdeskTicketComments table.
    /// </summary>
    public DbSet<HelpdeskTicketComment> HelpdeskTicketComments { get; set; } = null!;

    /// <summary>
    /// Gets or sets the OvertimeRequests table.
    /// </summary>
    public DbSet<OvertimeRequest> OvertimeRequests { get; set; } = null!;

    /// <summary>
    /// Gets or sets the OnboardingChecklists table.
    /// </summary>
    public DbSet<OnboardingChecklist> OnboardingChecklists { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Onboardings table.
    /// </summary>
    public DbSet<Onboarding> Onboardings { get; set; } = null!;

    /// <summary>
    /// Gets or sets the OnboardingItems table.
    /// </summary>
    public DbSet<OnboardingItem> OnboardingItems { get; set; } = null!;

    /// <summary>
    /// Gets or sets the FinancialYears table.
    /// </summary>
    public DbSet<FinancialYear> FinancialYears { get; set; } = null!;

    /// <summary>
    /// Gets or sets the Payheads table.
    /// </summary>
    public DbSet<Payhead> Payheads { get; set; } = null!;

    /// <summary>
    /// Gets or sets the SalaryRevisions table.
    /// </summary>
    public DbSet<SalaryRevision> SalaryRevisions { get; set; } = null!;

    /// <summary>
    /// Gets or sets the ShiftSwaps table.
    /// </summary>
    public DbSet<ShiftSwap> ShiftSwaps { get; set; } = null!;

    /// <summary>
    /// Gets or sets the ShiftRosters table.
    /// </summary>
    public DbSet<ShiftRoster> ShiftRosters { get; set; } = null!;

    /// <summary>
    /// Gets or sets the ShiftRosterDays table.
    /// </summary>
    public DbSet<ShiftRosterDay> ShiftRosterDays { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmployeeRosters table.
    /// </summary>
    public DbSet<EmployeeRoster> EmployeeRosters { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmployeeExits table.
    /// </summary>
    public DbSet<EmployeeExit> EmployeeExits { get; set; } = null!;

    /// <summary>
    /// Gets or sets the EmployeeExitItems table.
    /// </summary>
    public DbSet<EmployeeExitItem> EmployeeExitItems { get; set; } = null!;

    /// <inheritdoc />
    public void ExpectVersion<TEntity>(TEntity entity, uint? version) where TEntity : class
    {
        if (version is { } expected)
        {
            Entry(entity).Property("Version").OriginalValue = expected;
        }
    }

    /// <inheritdoc />
    public async Task EnsureTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction == null)
        {
            await Database.BeginTransactionAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is { } transaction)
        {
            await transaction.CommitAsync(cancellationToken);
            await transaction.DisposeAsync();
        }
    }

    /// <inheritdoc />
    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is { } transaction)
        {
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
        }
    }

    /// <summary>
    /// Saves all changes made in this context to the database, populating CreatedAt/UpdatedAt timestamps.
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries<AuditableEntity>();
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAt == default)
                {
                    entry.Entity.CreatedAt = now;
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Configures the database models.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        EncryptedFields.Apply(modelBuilder, _cipher);
        ApplyTenancyConventions(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
