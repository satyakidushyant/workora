namespace Workora.Persistence.Seeders;

/// <summary>
/// Contains compile-time catalog definition of all system permissions across all 37 modules.
/// </summary>
public static class PermissionCatalog
{
    /// <summary>
    /// Definition record for seeding permissions.
    /// </summary>
    /// <param name="Code">The permission unique code.</param>
    /// <param name="Name">The display name.</param>
    /// <param name="Module">The parent module name.</param>
    /// <param name="Description">The optional description.</param>
    public record PermissionDefinition(string Code, string Name, string Module, string Description);

    /// <summary>
    /// Gets all pre-configured system permissions.
    /// </summary>
    public static readonly IReadOnlyList<PermissionDefinition> SystemPermissions = new List<PermissionDefinition>
    {
        // SuperAdmin & Platform Module
        new("superadmin.access", "SuperAdmin Access", "Platform", "Allows full access to SaaS platform management and tenant switching"),
        new("superadmin.tenant.support", "Tenant Support Mode", "Platform", "Allows opening one organization in read-only support mode (X-Tenant-Id header)"),
        new("superadmin.tenant.write", "Tenant Support Write", "Platform", "Allows changing an organization's data while in support mode"),
        new("superadmin.tenant.sensitive", "Tenant Support Sensitive Data", "Platform", "Allows seeing bank details and document files while in support mode"),
        new("superadmin.users", "Workora Staff Accounts", "Platform", "Allows inviting Workora staff, changing their platform role and deactivating them"),

        // Tenant (organization) owner module
        new("tenant.manage", "Manage Organization", "Organization", "Allows the organization owner to manage the organization profile, users and company access"),
        new("company.create", "Create Company", "Organization", "Allows adding another company (legal entity) to the organization"),
        new("billing.view", "View Billing", "Organization", "Allows viewing the organization's plan, seats and invoices"),

        // Authentication Module
        new("auth.logout", "Logout", "Authentication", "Allows user logout"),
        new("auth.change-password", "Change Password", "Authentication", "Allows self-service password change"),
        new("auth.me", "View Profile", "Authentication", "Allows viewing own authenticated account profile"),
        new("auth.sessions", "List Sessions", "Authentication", "Allows listing active login sessions"),
        new("auth.logout-all", "Logout All Sessions", "Authentication", "Allows revoking all active login sessions"),

        // Users Module
        new("users.view", "View Users", "Users", "Allows viewing system user accounts"),
        new("users.create", "Create User", "Users", "Allows creating new user accounts"),
        new("users.update", "Update User", "Users", "Allows updating user account details"),
        new("users.deactivate", "Deactivate/Activate User", "Users", "Allows deactivating or reactivating user accounts"),
        new("users.assign-roles", "Assign User Roles", "Users", "Allows assigning roles to user accounts"),
        new("users.delete", "Delete User", "Users", "Allows hard deleting user accounts"),
        new("users.manage", "Manage Users / Admin Reset Password", "Users", "Allows administrative actions such as resetting user passwords"),

        // Roles Module
        new("roles.view", "View Roles", "Roles", "Allows viewing roles and role permissions"),
        new("roles.create", "Create Role", "Roles", "Allows creating new system or custom roles"),
        new("roles.update", "Update Role", "Roles", "Allows updating role name and description"),
        new("roles.delete", "Delete Role", "Roles", "Allows deleting non-system custom roles"),
        new("roles.manage-permissions", "Manage Role Permissions", "Roles", "Allows modifying permission assignments of roles"),

        // Permissions Module
        new("permissions.view", "View Permissions Catalog", "Permissions", "Allows viewing the full catalog of available system permissions"),

        // Company & Organization Module
        new("company.view", "View Company Profile", "Organization", "Allows viewing company profiles and legal details"),
        new("company.manage", "Manage Company Profile", "Organization", "Allows creating, editing, and uploading logo for companies"),
        new("companies.view", "View Companies", "Organization", "Allows viewing company profiles"),
        new("companies.manage", "Manage Companies", "Organization", "Allows managing company settings"),

        // Branches Module
        new("branches.view", "View Branches", "Organization", "Allows viewing organization branches"),
        new("branches.manage", "Manage Branches", "Organization", "Allows managing company branches"),

        // Departments Module
        new("departments.view", "View Departments", "Organization", "Allows viewing departments and org chart"),
        new("departments.create", "Create Department", "Organization", "Allows creating departments"),
        new("departments.update", "Update Department", "Organization", "Allows updating departments"),
        new("departments.delete", "Delete Department", "Organization", "Allows deleting departments"),
        new("departments.manage", "Manage Departments", "Organization", "Allows managing department hierarchy"),

        // Designations Module
        new("designations.view", "View Designations", "Organization", "Allows viewing job designations"),
        new("designations.create", "Create Designation", "Organization", "Allows creating job designations"),
        new("designations.update", "Update Designation", "Organization", "Allows updating job designations"),
        new("designations.delete", "Delete Designation", "Organization", "Allows deleting job designations"),
        new("designations.manage", "Manage Designations", "Organization", "Allows managing job designations"),

        // Employees Module
        new("employees.view", "View Employees", "Employees", "Allows viewing employee directory, 360 profiles, and history"),
        new("employees.create", "Create Employee", "Employees", "Allows onboarding new employees"),
        new("employees.update", "Update Employee", "Employees", "Allows editing employee records, bank details, and contacts"),
        new("employees.delete", "Terminate/Delete Employee", "Employees", "Allows terminating and removing employees"),
        new("employees.terminate", "Terminate Employment", "Employees", "Allows terminating employee contracts"),
        new("employees.transfer", "Transfer Employee", "Employees", "Allows departmental/branch transfers"),
        new("employees.self", "Self-Service Employee Profile", "Employees", "Allows employees to view and update their own profile"),

        // Shifts & Rosters Module
        new("shifts.view", "View Shifts", "Attendance", "Allows viewing shift configurations and monthly rosters"),
        new("shifts.manage", "Manage Shifts", "Attendance", "Allows creating, updating, assigning, and swapping shifts"),

        // Financial years
        new("exits.self", "Resign", "Lifecycle", "Allows an employee to resign and follow their own exit"),
        new("exits.view", "View Exits", "Lifecycle", "Allows seeing every exit of the company and ticking the settlement step"),
        new("exits.manage", "Manage Exits", "Lifecycle", "Allows accepting resignations, starting exits, clearance and completing exits"),
        new("financialyears.view", "View Financial Years", "Company", "Allows viewing the company's financial years"),
        new("financialyears.manage", "Manage Financial Years", "Company", "Allows adding, changing, closing and reopening financial years"),

        // Holidays Module
        new("holidays.view", "View Holidays", "Attendance", "Allows viewing company holiday calendar"),
        new("holidays.manage", "Manage Holidays", "Attendance", "Allows creating, updating, and importing holidays"),

        // Announcements (reading the current ones needs no permission)
        new("announcements.manage", "Manage Announcements", "Announcements", "Allows posting, changing and deleting company announcements"),

        // Attendance Module
        new("attendance.view", "View Attendance", "Attendance", "Allows viewing employee attendance records, history, and live presence"),
        new("attendance.manage", "Manage Attendance", "Attendance", "Allows importing punches and configuring policies"),
        new("attendance.approve", "Approve Attendance Corrections", "Attendance", "Allows approving/rejecting punch regularizations"),
        new("attendance.self", "Self-Service Attendance", "Attendance", "Allows self-punch (GPS/Web/Selfie) and regularization requests"),

        // Overtime Module
        new("overtime.self", "Request Overtime", "Overtime", "Allows employees to request and cancel their own overtime"),
        new("overtime.view", "View Overtime", "Overtime", "Allows viewing overtime requests (managers: their direct reports)"),
        new("overtime.approve", "Approve Overtime (Manager)", "Overtime", "Allows reporting managers to approve or reject their reports' overtime"),
        new("overtime.manage", "Manage Overtime", "Overtime", "Allows HR to see and decide on everyone's overtime"),

        // Leave Module
        new("leave.view", "View Leaves", "Leave", "Allows viewing leave requests, balances, and calendar"),
        new("leave.manage", "Manage Leaves", "Leave", "Allows configuring leave types and policies"),
        new("leave.apply", "Apply for Leave", "Leave", "Allows submitting and cancelling leave applications"),
        new("leave.approve", "Approve Leave Requests", "Leave", "Allows managers and HR to approve or reject leaves"),
        new("leave.self", "Self-Service Leave", "Leave", "Allows employees to manage own leaves"),

        // Salary Structure & Payheads Module
        new("salary.view", "View Salary Revisions", "Payroll", "Allows seeing every salary revision of the company"),
        new("salary.propose", "Propose Salary Revisions", "Payroll", "Allows proposing salary revisions (managers: for their direct reports)"),
        new("salary.review", "Review Salary Revisions", "Payroll", "Allows HR to review salary revisions and send them to finance"),
        new("salary.manage", "Approve Salary Revisions", "Payroll", "Allows finance to approve salary revisions, which changes the salary"),

        // Loans & Advances Module
        new("loans.view", "View Loans", "Loans", "Allows viewing employee loan accounts and EMI schedules"),
        new("loans.apply", "Apply for Loan", "Loans", "Allows submitting salary advance/loan requests"),
        new("loans.approve", "Approve Loan Requests", "Loans", "Allows finance to approve, pay out and close loans after HR has checked them"),
        new("loans.review", "Review Loan Requests", "Loans", "Allows HR to check loan requests and send them to finance"),

        // Expenses Module
        new("expenses.view", "View Expense Claims", "Expenses", "Allows viewing employee reimbursement claims"),
        new("expenses.submit", "Submit Expense Claim", "Expenses", "Allows submitting claims with receipt attachments"),
        new("expenses.approve", "Approve Expense Claims (Manager)", "Expenses", "Allows reporting managers to approve claims"),
        new("expenses.finance", "Finance Approve Expense Claims", "Expenses", "Allows finance to approve claims for reimbursement"),

        // Field Tracking Module
        new("field.view", "View Field Tracking", "FieldTracking", "Allows viewing where direct reports are and their client visits"),
        new("field.manage", "Manage Field Tracking", "FieldTracking", "Allows viewing everyone's locations, routes and client visits in the company"),
        new("field.track", "Track Field Visits", "FieldTracking", "Allows checking in and out of client visits and sharing one's location"),

        // Payroll Module
        new("payroll.view", "View Payroll", "Payroll", "Allows viewing payroll runs, breakdowns, and payslips"),
        new("payroll.manage", "Manage Payroll", "Payroll", "Allows initializing and updating payroll runs"),
        new("payroll.create", "Create Payroll Run", "Payroll", "Allows creating draft payroll runs"),
        new("payroll.process", "Process Payroll Run", "Payroll", "Allows calculating monthly earnings and deductions"),
        new("payroll.approve", "Approve Payroll Run", "Payroll", "Allows locking and finalizing payroll runs"),
        new("payroll.disburse", "Disburse Payroll", "Payroll", "Allows executing disbursement of approved payroll runs"),
        new("payroll.export", "Export Payroll Disbursement", "Payroll", "Allows exporting bank payment NEFT/RTGS files"),
        new("payroll.self", "Self-Service Payslips", "Payroll", "Allows employees to access their monthly payslips"),

        // Statutory & Compliance Module
        new("compliance.view", "View Statutory Compliance", "Compliance", "Allows viewing PF, ESIC, PT, and TDS computation summaries"),
        new("compliance.manage", "Manage Compliance Settings", "Compliance", "Allows configuring statutory tax rates and verifying declarations"),
        new("compliance.export", "Export Statutory Returns", "Compliance", "Allows exporting EPF ECR, ESIC returns, PT returns, and Form 16"),

        // Assets Module
        new("assets.self", "My Assets", "Assets", "Allows employees to see the assets handed to them"),
        new("assets.view", "View Assets", "Assets", "Allows viewing company hardware and equipment inventory"),
        new("assets.manage", "Manage Assets", "Assets", "Allows registering, allocating, returning, and servicing assets"),

        // Tasks Module
        new("tasks.view", "View Tasks", "Tasks", "Allows seeing and working on own tasks, and creating tasks for oneself"),
        new("tasks.create", "Create Tasks", "Tasks", "Allows giving tasks to direct reports and reviewing them"),
        new("tasks.manage", "Manage Tasks", "Tasks", "Allows seeing and managing every task of the company"),

        // Performance Module
        new("performance.view", "View Performance", "Performance", "Allows reviewing direct reports and seeing their goals"),
        new("performance.manage", "Manage Performance", "Performance", "Allows running review cycles, any review and goal, and signing off final ratings"),
        new("performance.self", "Self-Service Performance", "Performance", "Allows own goals and self reviews"),

        // Training Module
        new("training.view", "View Training", "Training", "Allows seeing every training program, who is enrolled and the outcomes"),
        new("training.manage", "Manage Training", "Training", "Allows running training programs, nominating anyone and recording outcomes"),

        // Helpdesk Module
        new("helpdesk.view", "Use Helpdesk", "Helpdesk", "Allows following own tickets, and handling tickets assigned to oneself"),
        new("helpdesk.create", "Raise Tickets", "Helpdesk", "Allows raising helpdesk tickets"),
        new("helpdesk.manage", "Work the Helpdesk Queue", "Helpdesk", "Allows seeing every ticket of the company, assigning, prioritising and resolving them"),

        // Documents Module
        new("documents.view", "View Documents", "Documents", "Allows viewing and downloading the company documents shown to every employee"),
        new("documents.manage", "Manage Documents", "Documents", "Allows seeing, uploading, verifying and deleting every employee and company document"),

        // Policies Module
        new("policies.view", "View Policies", "Policies", "Allows viewing company policies and acknowledging them"),
        new("policies.manage", "Manage Policies", "Policies", "Allows drafting, publishing versions, and compliance audits"),

        // Recruitment & Pre-Boarding Module
        new("recruitment.view", "View Recruitment", "Recruitment", "Allows seeing job postings, candidates, interview rounds and the timeline"),
        new("recruitment.create", "Manage Job Postings", "Recruitment", "Allows writing job postings and opening, pausing, closing and reopening them"),
        new("recruitment.manage", "Manage Candidates", "Recruitment", "Allows adding and moving candidates, scheduling interview rounds and writing notes"),
        new("recruitment.offer", "Make Offers and Hire", "Recruitment", "Allows drafting, sending and withdrawing offers, seeing pay, and creating the employee record on acceptance"),
        new("recruitment.interview", "Interview Candidates", "Recruitment", "Allows seeing the interview rounds given to oneself and submitting feedback on them"),

        // Onboarding Module
        new("onboarding.view", "View Onboarding", "Onboarding", "Allows viewing every new joiner's onboarding, the checklist and handed-in documents"),
        new("onboarding.manage", "Manage Onboarding", "Onboarding", "Allows setting up the onboarding checklist, starting onboardings and checking documents"),

        // Reports & Analytics Module
        new("reports.view", "View Reports", "Reports", "Allows viewing organizational reports and analytics"),
        new("reports.financial", "View Financial Reports", "Reports", "Allows viewing payroll cost and financial trends"),
        new("reports.export", "Export Reports", "Reports", "Allows exporting custom Excel and CSV reports"),

        // Dashboard Module
        new("dashboard.view", "View Dashboard", "Dashboard", "Allows accessing executive dashboard metrics"),

        // System Settings Module
        new("settings.view", "View Settings", "Settings", "Allows viewing system configuration parameters"),
        new("settings.manage", "Manage Settings", "Settings", "Allows updating system configuration parameters"),

        // Audit Logs Module
        new("audit.view", "View Audit Logs", "Audit", "Allows inspecting system security audit trails")
    };
}
