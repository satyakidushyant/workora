using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Logging;

namespace Workora.Persistence.Seeders;

/// <summary>
/// Seeds foundational Workora platform data.
///
/// This seeder is safe to run multiple times.
/// It creates missing system data and synchronizes
/// system role permission mappings.
/// </summary>
public sealed class DatabaseSeeder
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<DatabaseSeeder> _logger;
    private readonly ITenantContextSetter _tenantContext;

    /*
     * IMPORTANT:
     * For production, move this password to:
     *
     * Environment Variable:
     * WORKORA_SUPERADMIN_PASSWORD
     *
     * Do not keep production passwords in source code.
     */
    private const string DefaultPassword = "Admin@123";

    private const string SuperAdminEmail = "admin@workora.com";

    private static readonly HashSet<string> PlatformRoleNames =
        new(StringComparer.OrdinalIgnoreCase) { RoleNames.SuperAdmin, RoleNames.PlatformSupport, RoleNames.PlatformBilling };

    public DatabaseSeeder(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        ILogger<DatabaseSeeder> logger,
        ITenantContextSetter tenantContext)
    {
        _tenantContext = tenantContext;
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    /// <summary>
    /// Executes all database seeding operations.
    /// </summary>
    public async Task SeedAsync()
    {
        // Seeding writes platform data (permissions, system roles, plans, SuperAdmin) across all tenants.
        _tenantContext.SetSystem();

        _logger.LogInformation(
            DataSeedLogMessages.StartingWorkoraDatabaseSeedingProcess);

        var canConnect = await _context.Database.CanConnectAsync();

        if (!canConnect)
        {
            _logger.LogWarning(
                DataSeedLogMessages.DatabaseConnectionFailedSeedingSkipped);

            return;
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            // =========================================================
            // 1. SYSTEM PERMISSIONS
            // =========================================================
            await SeedPermissionsAsync();

            // Permissions must be saved before role mappings.
            await _context.SaveChangesAsync();

            // =========================================================
            // 2. SYSTEM ROLES
            // =========================================================
            await SeedRolesAsync();

            await _context.SaveChangesAsync();

            // =========================================================
            // 3. SUBSCRIPTION PLANS
            // =========================================================
            await SeedSubscriptionPlansAsync();

            await _context.SaveChangesAsync();

            // =========================================================
            // 4. ROOT SUPER ADMIN
            // =========================================================
            await SeedSuperAdminUsersAsync();

            await _context.SaveChangesAsync();

            // =========================================================
            // COMMIT
            // =========================================================
            await transaction.CommitAsync();

            _logger.LogInformation(
                DataSeedLogMessages.WorkoraDatabaseSeedingCompletedSuccessfully);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();

            _logger.LogError(
                ex,
                DataSeedLogMessages.DatabaseSeedingFailedTransactionRolledBack);

            throw;
        }
    }

    #region Permissions

    /// <summary>
    /// Synchronizes the system permission catalog into the database.
    /// Only missing permissions are added.
    /// </summary>
    private async Task SeedPermissionsAsync()
    {
        _logger.LogInformation(
            DataSeedLogMessages.CheckingSystemPermissions);

        var existingCodes = await _context.Permissions
            .Select(p => p.Code)
            .ToListAsync();

        var existingCodeSet =
            existingCodes.ToHashSet(
                StringComparer.OrdinalIgnoreCase);

        var permissionsToAdd =
            PermissionCatalog.SystemPermissions
                .Where(permission =>
                    !existingCodeSet.Contains(permission.Code))
                .Select(permission =>
                    Permission.Create(
                        permission.Code,
                        permission.Name,
                        permission.Module,
                        permission.Description))
                .ToList();

        if (!permissionsToAdd.Any())
        {
            _logger.LogInformation(
                DataSeedLogMessages.AllSystemPermissionsAlreadyExist);

            return;
        }

        await _context.Permissions.AddRangeAsync(
            permissionsToAdd);

        _logger.LogInformation(
            DataSeedLogMessages.NewPermissionsAdded,
            permissionsToAdd.Count);
    }

    #endregion

    #region Roles

    /// <summary>
    /// Seeds and synchronizes all Workora system roles.
    /// </summary>
    private async Task SeedRolesAsync()
    {
        _logger.LogInformation(
            DataSeedLogMessages.StartingSystemRoleSeeding);

        var allPermissions =
            await _context.Permissions
                .AsNoTracking()
                .ToListAsync();

        var permissionMap =
            allPermissions.ToDictionary(
                permission => permission.Code,
                permission => permission.Id,
                StringComparer.OrdinalIgnoreCase);

        var roleDefinitions =
            GetRoleDefinitions(permissionMap);

        foreach (var roleDefinition in roleDefinitions)
        {
            await UpsertRoleWithPermissionsAsync(
                roleDefinition.Name,
                roleDefinition.Description,
                roleDefinition.PermissionCodes,
                permissionMap);
        }

        _logger.LogInformation(
            DataSeedLogMessages.SystemRoleSeedingCompleted);
    }

    /// <summary>
    /// Defines all Workora platform system roles.
    /// </summary>
    private List<RoleSeedDefinition> GetRoleDefinitions(
        Dictionary<string, int> permissionMap)
    {
        // =============================================================
        // SUPER ADMIN
        // =============================================================

        var superAdminPermissions =
            permissionMap.Keys.ToList();


        // =============================================================
        // HR ADMIN
        // =============================================================

        var hrAdminPermissions =
            permissionMap.Keys
                .Where(code =>
                    // Authentication
                    code.StartsWith(PermissionPrefixes.Auth) ||

                    // Users
                    code.StartsWith("users.") ||

                    // Company profile: view and edit. Adding, deactivating and reactivating companies stays with the owner (FR-06.3).
                    (code.StartsWith("company.") && code != PolicyNames.Company.Create) ||
                    code.StartsWith("companies.") ||

                    // Organization
                    code.StartsWith("branches.") ||
                    code.StartsWith("departments.") ||
                    code.StartsWith("designations.") ||

                    // Employees
                    code.StartsWith("employees.") ||

                    // Attendance
                    code.StartsWith("attendance.") ||

                    // Overtime
                    code.StartsWith("overtime.") ||

                    // Leave
                    code.StartsWith("leave.") ||

                    // Shift
                    code.StartsWith("shifts.") ||

                    // Holidays
                    code.StartsWith("holidays.") ||

                    // Announcements
                    code.StartsWith("announcements.") ||

                    // Financial years
                    code.StartsWith("financialyears.") ||

                    // Exits: resign, see, accept, clear and complete
                    code.StartsWith("exits.") ||

                    // Salary revisions: see, propose and review (finance approves)
                    code == PolicyNames.Salary.View ||
                    code == PolicyNames.Salary.Propose ||
                    code == PolicyNames.Salary.Review ||

                    // Loans: see and check requests (finance approves)
                    code == PolicyNames.Loans.View ||
                    code == PolicyNames.Loans.Review ||

                    // Their own requests and pay, like every employee
                    code == PolicyNames.Expenses.Submit ||
                    code == PolicyNames.Loans.Apply ||
                    code == PolicyNames.Payroll.Self ||

                    // Roles: see them to choose one when adding a user (only the owner changes roles)
                    code == PolicyNames.Roles.View ||
                    code == PolicyNames.Permissions.View ||

                    // Company settings (read; the owner changes them)
                    code == PolicyNames.Settings.View ||

                    // Field tracking
                    code.StartsWith("field.") ||

                    // Recruitment
                    code.StartsWith("recruitment.") ||

                    // Onboarding
                    code.StartsWith("onboarding.") ||

                    // Performance
                    code.StartsWith("performance.") ||

                    // Training
                    code.StartsWith("training.") ||

                    // Assets
                    code.StartsWith("assets.") ||

                    // Tasks
                    code.StartsWith("tasks.") ||

                    // Helpdesk
                    code.StartsWith("helpdesk.") ||

                    // Documents
                    code.StartsWith("documents.") ||

                    // Policies
                    code.StartsWith("policies.") ||

                    // Reports
                    code.StartsWith("reports.") ||

                    // Dashboard
                    code.StartsWith("dashboard.") ||

                    // Settings View Only
                    code == PolicyNames.Settings.View ||

                    // Audit log and sign-in history (read only)
                    code == PolicyNames.Audit.View)
                .ToList();


        // =============================================================
        // FINANCE MANAGER
        // =============================================================

        var financePermissions =
            permissionMap.Keys
                .Where(code =>
                    // Authentication
                    code.StartsWith(PermissionPrefixes.Auth) ||

                    // Company Read Access
                    code == PolicyNames.Company.View ||
                    code == "companies.view" ||

                    // Organization Read Access
                    code == PolicyNames.Branches.View ||
                    code == PolicyNames.Departments.View ||
                    code == PolicyNames.Designations.View ||

                    // Employee Read Access
                    code == PolicyNames.Employees.View ||

                    // Exits: see them and tick the final settlement; resign
                    code == PolicyNames.Exits.View ||
                    code == PolicyNames.Exits.Self ||

                    // Salary revisions: see, propose and approve (HR reviews before)
                    (code.StartsWith("salary.") && code != PolicyNames.Salary.Review) ||

                    // Payroll
                    code.StartsWith("payroll.") ||

                    // Financial years
                    code.StartsWith("financialyears.") ||

                    // Company settings (read; the owner changes them)
                    code == PolicyNames.Settings.View ||

                    // Compliance
                    code.StartsWith("compliance.") ||

                    // Loans: approve, pay out and close (HR checks requests before)
                    (code.StartsWith("loans.") && code != PolicyNames.Loans.Review) ||

                    // Expenses
                    code.StartsWith("expenses.") ||

                    // Reports
                    code.StartsWith("reports.") ||

                    // Dashboard
                    code.StartsWith("dashboard."))
                .ToList();


        // =============================================================
        // MANAGER
        // =============================================================

        var managerPermissions =
            permissionMap.Keys
                .Where(code =>
                    // Authentication
                    code.StartsWith(PermissionPrefixes.Auth) ||

                    // Company
                    code == PolicyNames.Company.View ||
                    code == "companies.view" ||

                    // Employee
                    code == PolicyNames.Employees.View ||
                    code == "employees.self" ||

                    // Organization
                    code == PolicyNames.Departments.View ||
                    code == PolicyNames.Designations.View ||
                    code == PolicyNames.Branches.View ||

                    // Shift
                    code == PolicyNames.Shifts.View ||

                    // Holiday
                    code == PolicyNames.Holidays.View ||

                    // Attendance
                    code == PolicyNames.Attendance.View ||
                    code == PolicyNames.Attendance.Self ||
                    code == PolicyNames.Attendance.Approve ||

                    // Leave
                    code == PolicyNames.Leave.View ||
                    code == "leave.self" ||
                    code == PolicyNames.Leave.Apply ||
                    code == PolicyNames.Leave.Approve ||

                    // Expenses
                    code == PolicyNames.Expenses.View ||
                    code == PolicyNames.Expenses.Submit ||
                    code == PolicyNames.Expenses.Approve ||

                    // Overtime (direct reports only)
                    code == PolicyNames.Overtime.Self ||

                    // Resign
                    code == PolicyNames.Exits.Self ||

                    // Salary revisions (propose for direct reports)
                    code == PolicyNames.Salary.Propose ||

                    // Field tracking (own visits; direct reports' locations and visits)
                    code == PolicyNames.Field.Track ||
                    code == PolicyNames.Field.View ||

                    // Assets (own only)
                    code == PolicyNames.Assets.Self ||
                    code == PolicyNames.Overtime.View ||
                    code == "overtime.approve" ||

                    // Tasks (own and direct reports')
                    code == PolicyNames.Tasks.View ||
                    code == PolicyNames.Tasks.Create ||

                    // Performance (own, and reviews and goals of direct reports)
                    code == PolicyNames.Performance.Self ||
                    code == PolicyNames.Performance.View ||

                    // Helpdesk
                    code == PolicyNames.Helpdesk.View ||
                    code == PolicyNames.Helpdesk.Create ||

                    // Recruitment (interview rounds given to them)
                    code == PolicyNames.Recruitment.Interview ||

                    // Documents
                    code == PolicyNames.Documents.View ||

                    // Policies
                    code == PolicyNames.Policies.View ||

                    // Reports
                    code == PolicyNames.Reports.View ||

                    // Dashboard
                    code == PolicyNames.Dashboard.View ||

                    // Payroll Self
                    code == PolicyNames.Payroll.Self ||

                    // Loans (own requests only; the company list is for finance)
                    code == PolicyNames.Loans.Apply)
                .ToList();


        // =============================================================
        // EMPLOYEE
        // =============================================================

        var employeePermissions =
            permissionMap.Keys
                .Where(code =>
                    // Authentication
                    code.StartsWith(PermissionPrefixes.Auth) ||

                    // Resign
                    code == PolicyNames.Exits.Self ||

                    // Employee
                    code == "employees.self" ||
                    code == PolicyNames.Employees.View ||

                    // Organization
                    code == PolicyNames.Departments.View ||
                    code == PolicyNames.Designations.View ||
                    code == PolicyNames.Branches.View ||

                    // Company
                    code == PolicyNames.Company.View ||
                    code == "companies.view" ||

                    // Shift
                    code == PolicyNames.Shifts.View ||

                    // Holidays
                    code == PolicyNames.Holidays.View ||

                    // Training
                    code == PolicyNames.Training.View ||

                    // Attendance
                    code == PolicyNames.Attendance.Self ||
                    code == PolicyNames.Attendance.View ||

                    // Leave
                    code == "leave.self" ||
                    code == PolicyNames.Leave.Apply ||

                    // Payroll
                    code == PolicyNames.Payroll.Self ||

                    // Performance
                    code == PolicyNames.Performance.Self ||

                    // Expenses (own claims only)
                    code == PolicyNames.Expenses.Submit ||

                    // Overtime (own requests only)
                    code == PolicyNames.Overtime.Self ||

                    // Field tracking (own visits and location)
                    code == PolicyNames.Field.Track ||

                    // Assets (own only)
                    code == PolicyNames.Assets.Self ||

                    // Loans (own requests only)
                    code == PolicyNames.Loans.Apply ||

                    // Tasks
                    code == PolicyNames.Tasks.View ||

                    // Helpdesk
                    code == PolicyNames.Helpdesk.Create ||
                    code == PolicyNames.Helpdesk.View ||

                    // Documents
                    code == PolicyNames.Documents.View ||

                    // Policies
                    code == PolicyNames.Policies.View)

                // No dashboard.view: the organization dashboard is for the admin tier (FR-AC.11); employees get their own.
                .ToList();


        // =============================================================
        // TENANT ADMIN (organization owner) — every tenant permission
        // =============================================================

        var tenantAdminPermissions =
            permissionMap.Keys
                .Where(code => !RoleGuard.IsPlatformPermission(code))
                .ToList();

        // =============================================================
        // PLATFORM SUPPORT — opens tenants in support mode, read-only
        // =============================================================

        var platformSupportPermissions =
            permissionMap.Keys
                .Where(code => code.Equals("superadmin.tenant.support", StringComparison.OrdinalIgnoreCase) ||
                               code.StartsWith(PermissionPrefixes.Auth, StringComparison.OrdinalIgnoreCase) ||
                               code.EndsWith(".view", StringComparison.OrdinalIgnoreCase))
                .Where(code => !code.Equals(PolicyNames.Billing.View, StringComparison.OrdinalIgnoreCase))
                .ToList();

        // =============================================================
        // PLATFORM BILLING — plans and subscriptions (P4 adds billing permissions)
        // =============================================================

        var platformBillingPermissions =
            permissionMap.Keys
                .Where(code => code.StartsWith(PermissionPrefixes.Auth, StringComparison.OrdinalIgnoreCase))
                .ToList();

        return new List<RoleSeedDefinition>
        {
            new(
                RoleNames.SuperAdmin,
                "Full platform owner with unrestricted access across all tenants, subscriptions, organizations, and system settings.",
                superAdminPermissions),

            new(
                RoleNames.PlatformSupport,
                "Workora support staff: opens an organization in read-only support mode to help its users.",
                platformSupportPermissions),

            new(
                RoleNames.PlatformBilling,
                "Workora billing staff: manages plans and subscriptions.",
                platformBillingPermissions),

            new(
                RoleNames.TenantAdmin,
                "Organization owner: every organization permission, including users, roles, company access and billing.",
                tenantAdminPermissions),

            new(
                RoleNames.HRAdmin,
                "Human resource administrator responsible for workforce lifecycle, employees, attendance, leave, recruitment, and policies.",
                hrAdminPermissions),

            new(
                RoleNames.FinanceManager,
                "Finance and payroll administrator responsible for compensation, payroll, statutory compliance, loans, and expenses.",
                financePermissions),

            new(
                RoleNames.Manager,
                "People manager with team management and approval authority.",
                managerPermissions),

            new(
                RoleNames.Employee,
                "Standard employee self-service role.",
                employeePermissions)
        };
    }

    #endregion

    #region Role Permission Synchronization

    /// <summary>
    /// Creates or updates a system role and synchronizes
    /// its permission mappings.
    /// </summary>
    private async Task UpsertRoleWithPermissionsAsync(
        string roleName,
        string description,
        IEnumerable<string> assignedPermissionCodes,
        Dictionary<string, int> permissionMap)
    {
        var role =
            await _context.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(
                    r => r.Name == roleName);

        // =============================================================
        // CREATE ROLE
        // =============================================================

        if (role == null)
        {
            _logger.LogInformation(
                DataSeedLogMessages.CreatingSystemRole,
                roleName);

            role = Role.Create(
                roleName,
                description,
                isSystemRole: true,
                isPlatformRole: PlatformRoleNames.Contains(roleName));

            await _context.Roles.AddAsync(role);

            // Save required to generate Role ID
            await _context.SaveChangesAsync();

            // Reload role with permissions
            role =
                await _context.Roles
                    .Include(r => r.RolePermissions)
                    .FirstAsync(
                        r => r.Id == role.Id);
        }

        if (PlatformRoleNames.Contains(roleName) && !role.IsPlatformRole)
        {
            role.MarkAsPlatformRole();
        }

        // =============================================================
        // DESIRED PERMISSIONS
        // =============================================================

        var desiredPermissionIds =
            assignedPermissionCodes
                .Where(permissionMap.ContainsKey)
                .Select(code => permissionMap[code])
                .Distinct()
                .ToHashSet();

        // =============================================================
        // EXISTING PERMISSIONS
        // =============================================================

        var existingPermissionIds =
            role.RolePermissions
                .Select(rolePermission =>
                    rolePermission.PermissionId)
                .ToHashSet();

        // =============================================================
        // ADD MISSING PERMISSIONS
        // =============================================================

        var permissionsToAdd =
            desiredPermissionIds
                .Where(permissionId =>
                    !existingPermissionIds.Contains(
                        permissionId))
                .Select(permissionId =>
                    RolePermission.Create(
                        role.Id,
                        permissionId))
                .ToList();

        if (permissionsToAdd.Any())
        {
            await _context.RolePermissions
                .AddRangeAsync(permissionsToAdd);
        }

        // =============================================================
        // REMOVE OUTDATED PERMISSIONS
        // =============================================================

        var permissionsToRemove =
            role.RolePermissions
                .Where(rolePermission =>
                    !desiredPermissionIds.Contains(
                        rolePermission.PermissionId))
                .ToList();

        if (permissionsToRemove.Any())
        {
            _context.RolePermissions
                .RemoveRange(permissionsToRemove);
        }

        _logger.LogInformation(
            DataSeedLogMessages.RoleSynchronizedAddedRemoved,
            roleName,
            permissionsToAdd.Count,
            permissionsToRemove.Count);
    }

    #endregion

    #region Subscription Plans

    /// <summary>
    /// Seeds Workora SaaS subscription plans.
    /// </summary>
    private async Task SeedSubscriptionPlansAsync()
    {
        _logger.LogInformation(
            DataSeedLogMessages.CheckingSubscriptionPlans);

        var subscriptionPlans =
            GetSubscriptionPlanDefinitions();

        foreach (var planDefinition in subscriptionPlans)
        {
            var code = planDefinition.Name.ToUpperInvariant();
            var (modules, maxCompanies, trialDays) = PlanCatalog.For(code);

            var existingPlan =
                await _context.SubscriptionPlans
                    .Include(plan => plan.Modules)
                    .FirstOrDefaultAsync(
                        plan =>
                            plan.Code == code || plan.Name == planDefinition.Name);

            if (existingPlan != null)
            {
                // Plans created before module licensing get their default modules once.
                if (existingPlan.Modules.Count == 0)
                {
                    existingPlan.SetModules(modules);
                    existingPlan.UpdateLimits(maxCompanies, trialDays, existingPlan.IsPublic);
                    _logger.LogInformation(
                        DataSeedLogMessages.AddedDefaultModulesToSubscriptionPlan,
                        planDefinition.Name);
                }

                continue;
            }

            var plan =
                SubscriptionPlan.Create(
                    planDefinition.Name,
                    planDefinition.Description,
                    planDefinition.Price,
                    planDefinition.EmployeeLimit,
                    planDefinition.BillingCycle,
                    code,
                    maxCompanies,
                    trialDays);
            plan.SetModules(modules);

            await _context.SubscriptionPlans
                .AddAsync(plan);

            _logger.LogInformation(
                DataSeedLogMessages.CreatedSubscriptionPlan,
                planDefinition.Name);
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Defines Workora SaaS subscription plans.
    /// </summary>
    private static List<SubscriptionPlanSeedDefinition>
        GetSubscriptionPlanDefinitions()
    {
        return new List<SubscriptionPlanSeedDefinition>
        {
            new(
                Name: "Starter",
                Description:
                "Ideal for emerging startups and small teams with up to 25 employees.",
                Price: 49.00m,
                EmployeeLimit: 25,
                BillingCycle:
                SubscriptionBillingCycle.Monthly),

            new(
                Name: "Growth",
                Description:
                "Designed for growing organizations with up to 250 employees.",
                Price: 199.00m,
                EmployeeLimit: 250,
                BillingCycle:
                SubscriptionBillingCycle.Monthly),

            new(
                Name: "Enterprise",
                Description:
                "Enterprise-grade HRMS with high employee capacity, advanced features, and dedicated support.",
                Price: 499.00m,
                EmployeeLimit: 10000,
                BillingCycle:
                SubscriptionBillingCycle.Monthly)
        };
    }

    #endregion

    #region Super Admin

    /// <summary>
    /// Seeds the root Workora platform administrator.
    /// </summary>
    private async Task SeedSuperAdminUsersAsync()
    {
        _logger.LogInformation(
            DataSeedLogMessages.CheckingRootSuperAdminAccount);

        // =============================================================
        // GET SUPER ADMIN ROLE
        // =============================================================

        var superAdminRole =
            await _context.Roles
                .FirstOrDefaultAsync(
                    role =>
                        role.Name == RoleNames.SuperAdmin);

        if (superAdminRole == null)
        {
            throw new InvalidOperationException(
                "SuperAdmin role was not found. Role seeding failed.");
        }

        // =============================================================
        // CREATE EMAIL VALUE OBJECT
        // =============================================================

        var email =
            EmailAddress.Create(
                SuperAdminEmail);

        // =============================================================
        // FIND USER
        // =============================================================

        var user =
            await _context.Users
                .FirstOrDefaultAsync(
                    existingUser =>
                        existingUser.Email == email);

        // =============================================================
        // CREATE USER
        // =============================================================

        if (user == null)
        {
            var password =
                Environment.GetEnvironmentVariable(
                    "WORKORA_SUPERADMIN_PASSWORD")
                ?? DefaultPassword;

            var passwordHash =
                _passwordHasher
                    .HashPassword(password);

            user =
                User.Create(
                    email,
                    "Super",
                    "Admin",
                    passwordHash);

            await _context.Users
                .AddAsync(user);

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                DataSeedLogMessages.RootSuperAdminCreatedSuccessfully,
                SuperAdminEmail);
        }
        else
        {
            _logger.LogInformation(
                DataSeedLogMessages.RootSuperAdminAlreadyExists,
                SuperAdminEmail);
        }

        // =============================================================
        // ASSIGN SUPER ADMIN ROLE
        // =============================================================

        var hasRole =
            await _context.UserRoles
                .AnyAsync(userRole =>
                    userRole.UserId == user.Id &&
                    userRole.RoleId == superAdminRole.Id);

        if (!hasRole)
        {
            await _context.UserRoles
                .AddAsync(
                    UserRole.Create(
                        user.Id,
                        superAdminRole.Id));

            _logger.LogInformation(
                DataSeedLogMessages.SuperAdminRoleAssignedTo,
                SuperAdminEmail);
        }
    }

    #endregion

    #region Seed Models

    /// <summary>
    /// Internal system role definition.
    /// </summary>
    private sealed record RoleSeedDefinition(
        string Name,
        string Description,
        IEnumerable<string> PermissionCodes);


    /// <summary>
    /// Internal subscription plan definition.
    /// </summary>
    private sealed record SubscriptionPlanSeedDefinition(
        string Name,
        string Description,
        decimal Price,
        int EmployeeLimit,
        SubscriptionBillingCycle BillingCycle);

    #endregion
}
