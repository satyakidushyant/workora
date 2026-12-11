namespace Workora.Shared.Constants.Authorization;

/// <summary>
/// Authorization policy names. Each one is a permission code (<c>module.action</c>) checked by the permission policy provider.
/// </summary>
public static class PolicyNames
{
    /// <summary>Policies of the <c>announcements</c> permissions.</summary>
    public static class Announcements
    {
        /// <summary><c>announcements.manage</c>: post, change and delete company announcements. Reading the current ones needs no permission.</summary>
        public const string Manage = "announcements.manage";
    }

    /// <summary>Policies of the <c>assets</c> permissions.</summary>
    public static class Assets
    {
        /// <summary><c>assets.manage</c></summary>
        public const string Manage = "assets.manage";

        /// <summary><c>assets.self</c></summary>
        public const string Self = "assets.self";

        /// <summary><c>assets.view</c></summary>
        public const string View = "assets.view";
    }

    /// <summary>Policies of the <c>attendance</c> permissions.</summary>
    public static class Attendance
    {
        /// <summary><c>attendance.approve</c></summary>
        public const string Approve = "attendance.approve";

        /// <summary><c>attendance.manage</c></summary>
        public const string Manage = "attendance.manage";

        /// <summary><c>attendance.self</c></summary>
        public const string Self = "attendance.self";

        /// <summary><c>attendance.view</c></summary>
        public const string View = "attendance.view";
    }

    /// <summary>Policies of the <c>audit</c> permissions.</summary>
    public static class Audit
    {
        /// <summary><c>audit.view</c></summary>
        public const string View = "audit.view";
    }

    /// <summary>Policies of the <c>auth</c> permissions.</summary>
    public static class Auth
    {
        /// <summary><c>auth.change-password</c></summary>
        public const string ChangePassword = "auth.change-password";

        /// <summary><c>auth.logout</c></summary>
        public const string Logout = "auth.logout";

        /// <summary><c>auth.logout-all</c></summary>
        public const string LogoutAll = "auth.logout-all";

        /// <summary><c>auth.me</c></summary>
        public const string Me = "auth.me";

        /// <summary><c>auth.sessions</c></summary>
        public const string Sessions = "auth.sessions";
    }

    /// <summary>Policies of the <c>billing</c> permissions.</summary>
    public static class Billing
    {
        /// <summary><c>billing.view</c></summary>
        public const string View = "billing.view";
    }

    /// <summary>Policies of the <c>branches</c> permissions.</summary>
    public static class Branches
    {
        /// <summary><c>branches.manage</c></summary>
        public const string Manage = "branches.manage";

        /// <summary><c>branches.view</c></summary>
        public const string View = "branches.view";
    }

    /// <summary>Policies of the <c>company</c> permissions.</summary>
    public static class Company
    {
        /// <summary><c>company.create</c></summary>
        public const string Create = "company.create";

        /// <summary><c>company.manage</c></summary>
        public const string Manage = "company.manage";

        /// <summary><c>company.view</c></summary>
        public const string View = "company.view";
    }

    /// <summary>Policies of the <c>compliance</c> permissions.</summary>
    public static class Compliance
    {
        /// <summary><c>compliance.export</c></summary>
        public const string Export = "compliance.export";

        /// <summary><c>compliance.manage</c></summary>
        public const string Manage = "compliance.manage";

        /// <summary><c>compliance.view</c></summary>
        public const string View = "compliance.view";
    }

    /// <summary>Policies of the <c>dashboard</c> permissions.</summary>
    public static class Dashboard
    {
        /// <summary><c>dashboard.view</c></summary>
        public const string View = "dashboard.view";
    }

    /// <summary>Policies of the <c>departments</c> permissions.</summary>
    public static class Departments
    {
        /// <summary><c>departments.create</c></summary>
        public const string Create = "departments.create";

        /// <summary><c>departments.delete</c></summary>
        public const string Delete = "departments.delete";

        /// <summary><c>departments.update</c></summary>
        public const string Update = "departments.update";

        /// <summary><c>departments.view</c></summary>
        public const string View = "departments.view";
    }

    /// <summary>Policies of the <c>designations</c> permissions.</summary>
    public static class Designations
    {
        /// <summary><c>designations.create</c></summary>
        public const string Create = "designations.create";

        /// <summary><c>designations.delete</c></summary>
        public const string Delete = "designations.delete";

        /// <summary><c>designations.update</c></summary>
        public const string Update = "designations.update";

        /// <summary><c>designations.view</c></summary>
        public const string View = "designations.view";
    }

    /// <summary>Policies of the <c>documents</c> permissions.</summary>
    public static class Documents
    {
        /// <summary><c>documents.manage</c></summary>
        public const string Manage = "documents.manage";

        /// <summary><c>documents.view</c></summary>
        public const string View = "documents.view";
    }

    /// <summary>Policies of the <c>employees</c> permissions.</summary>
    public static class Employees
    {
        /// <summary><c>employees.create</c></summary>
        public const string Create = "employees.create";

        /// <summary><c>employees.terminate</c></summary>
        public const string Terminate = "employees.terminate";

        /// <summary><c>employees.transfer</c></summary>
        public const string Transfer = "employees.transfer";

        /// <summary><c>employees.update</c></summary>
        public const string Update = "employees.update";

        /// <summary><c>employees.view</c></summary>
        public const string View = "employees.view";
    }

    /// <summary>Policies of the <c>expenses</c> permissions.</summary>
    public static class Expenses
    {
        /// <summary><c>expenses.approve</c></summary>
        public const string Approve = "expenses.approve";

        /// <summary><c>expenses.finance</c></summary>
        public const string Finance = "expenses.finance";

        /// <summary><c>expenses.submit</c></summary>
        public const string Submit = "expenses.submit";

        /// <summary><c>expenses.view</c></summary>
        public const string View = "expenses.view";
    }

    /// <summary>Policies of the <c>field</c> permissions.</summary>
    public static class Field
    {
        /// <summary><c>field.manage</c></summary>
        public const string Manage = "field.manage";

        /// <summary><c>field.track</c></summary>
        public const string Track = "field.track";

        /// <summary><c>field.view</c></summary>
        public const string View = "field.view";
    }

    /// <summary>Policies of the <c>helpdesk</c> permissions.</summary>
    public static class Helpdesk
    {
        /// <summary><c>helpdesk.create</c></summary>
        public const string Create = "helpdesk.create";

        /// <summary><c>helpdesk.manage</c></summary>
        public const string Manage = "helpdesk.manage";

        /// <summary><c>helpdesk.view</c></summary>
        public const string View = "helpdesk.view";
    }

    /// <summary>Policies of the <c>exits</c> permissions.</summary>
    public static class Exits
    {
        /// <summary><c>exits.manage</c>: accepts resignations, starts exits, ticks the clearance and completes them (HR).</summary>
        public const string Manage = "exits.manage";

        /// <summary><c>exits.self</c>: resigns and follows one's own exit.</summary>
        public const string Self = "exits.self";

        /// <summary><c>exits.view</c>: sees every exit of the company; finance ticks the settlement step.</summary>
        public const string View = "exits.view";
    }

    /// <summary>Policies of the <c>financialyears</c> permissions.</summary>
    public static class FinancialYears
    {
        /// <summary><c>financialyears.manage</c></summary>
        public const string Manage = "financialyears.manage";

        /// <summary><c>financialyears.view</c></summary>
        public const string View = "financialyears.view";
    }

    /// <summary>Policies of the <c>holidays</c> permissions.</summary>
    public static class Holidays
    {
        /// <summary><c>holidays.manage</c></summary>
        public const string Manage = "holidays.manage";

        /// <summary><c>holidays.view</c></summary>
        public const string View = "holidays.view";
    }

    /// <summary>Policies of the <c>leave</c> permissions.</summary>
    public static class Leave
    {
        /// <summary><c>leave.apply</c></summary>
        public const string Apply = "leave.apply";

        /// <summary><c>leave.approve</c></summary>
        public const string Approve = "leave.approve";

        /// <summary><c>leave.manage</c></summary>
        public const string Manage = "leave.manage";

        /// <summary><c>leave.view</c></summary>
        public const string View = "leave.view";
    }

    /// <summary>Policies of the <c>loans</c> permissions.</summary>
    public static class Loans
    {
        /// <summary><c>loans.apply</c></summary>
        public const string Apply = "loans.apply";

        /// <summary><c>loans.approve</c>: finance approves and pays out loans HR has checked.</summary>
        public const string Approve = "loans.approve";

        /// <summary><c>loans.review</c>: HR checks loan requests and sends them to finance.</summary>
        public const string Review = "loans.review";

        /// <summary><c>loans.view</c></summary>
        public const string View = "loans.view";
    }

    /// <summary>Policies of the <c>onboarding</c> permissions.</summary>
    public static class Onboarding
    {
        /// <summary><c>onboarding.manage</c></summary>
        public const string Manage = "onboarding.manage";

        /// <summary><c>onboarding.view</c></summary>
        public const string View = "onboarding.view";
    }

    /// <summary>Policies of the <c>overtime</c> permissions.</summary>
    public static class Overtime
    {
        /// <summary><c>overtime.self</c></summary>
        public const string Self = "overtime.self";

        /// <summary><c>overtime.view</c></summary>
        public const string View = "overtime.view";
    }

    /// <summary>Policies of the <c>payroll</c> permissions.</summary>
    public static class Payroll
    {
        /// <summary><c>payroll.approve</c></summary>
        public const string Approve = "payroll.approve";

        /// <summary><c>payroll.disburse</c></summary>
        public const string Disburse = "payroll.disburse";

        /// <summary><c>payroll.export</c></summary>
        public const string Export = "payroll.export";

        /// <summary><c>payroll.manage</c></summary>
        public const string Manage = "payroll.manage";

        /// <summary><c>payroll.process</c></summary>
        public const string Process = "payroll.process";

        /// <summary><c>payroll.self</c></summary>
        public const string Self = "payroll.self";

        /// <summary><c>payroll.view</c></summary>
        public const string View = "payroll.view";
    }

    /// <summary>Policies of the <c>performance</c> permissions.</summary>
    public static class Performance
    {
        /// <summary><c>performance.manage</c></summary>
        public const string Manage = "performance.manage";

        /// <summary><c>performance.self</c></summary>
        public const string Self = "performance.self";

        /// <summary><c>performance.view</c></summary>
        public const string View = "performance.view";
    }

    /// <summary>Policies of the <c>permissions</c> permissions.</summary>
    public static class Permissions
    {
        /// <summary><c>permissions.view</c></summary>
        public const string View = "permissions.view";
    }

    /// <summary>Policies of the <c>policies</c> permissions.</summary>
    public static class Policies
    {
        /// <summary><c>policies.manage</c></summary>
        public const string Manage = "policies.manage";

        /// <summary><c>policies.view</c></summary>
        public const string View = "policies.view";
    }

    /// <summary>Policies of the <c>recruitment</c> permissions.</summary>
    public static class Recruitment
    {
        /// <summary><c>recruitment.create</c></summary>
        public const string Create = "recruitment.create";

        /// <summary><c>recruitment.interview</c></summary>
        public const string Interview = "recruitment.interview";

        /// <summary><c>recruitment.manage</c></summary>
        public const string Manage = "recruitment.manage";

        /// <summary><c>recruitment.offer</c></summary>
        public const string Offer = "recruitment.offer";

        /// <summary><c>recruitment.view</c></summary>
        public const string View = "recruitment.view";
    }

    /// <summary>Policies of the <c>reports</c> permissions.</summary>
    public static class Reports
    {
        /// <summary><c>reports.export</c></summary>
        public const string Export = "reports.export";

        /// <summary><c>reports.view</c></summary>
        public const string View = "reports.view";
    }

    /// <summary>Policies of the <c>roles</c> permissions.</summary>
    public static class Roles
    {
        /// <summary><c>roles.create</c></summary>
        public const string Create = "roles.create";

        /// <summary><c>roles.delete</c></summary>
        public const string Delete = "roles.delete";

        /// <summary><c>roles.manage-permissions</c></summary>
        public const string ManagePermissions = "roles.manage-permissions";

        /// <summary><c>roles.update</c></summary>
        public const string Update = "roles.update";

        /// <summary><c>roles.view</c></summary>
        public const string View = "roles.view";
    }

    /// <summary>Policies of the <c>salary</c> permissions.</summary>
    public static class Salary
    {
        /// <summary><c>salary.manage</c>: approves salary revisions (finance, the last step).</summary>
        public const string Manage = "salary.manage";

        /// <summary><c>salary.propose</c>: proposes salary revisions (managers for their direct reports).</summary>
        public const string Propose = "salary.propose";

        /// <summary><c>salary.review</c>: reviews salary revisions before finance (HR).</summary>
        public const string Review = "salary.review";

        /// <summary><c>salary.view</c>: sees every salary revision of the company.</summary>
        public const string View = "salary.view";
    }

    /// <summary>Policies of the <c>settings</c> permissions.</summary>
    public static class Settings
    {
        /// <summary><c>settings.manage</c></summary>
        public const string Manage = "settings.manage";

        /// <summary><c>settings.view</c></summary>
        public const string View = "settings.view";
    }

    /// <summary>Policies of the <c>shifts</c> permissions.</summary>
    public static class Shifts
    {
        /// <summary><c>shifts.manage</c></summary>
        public const string Manage = "shifts.manage";

        /// <summary><c>shifts.view</c></summary>
        public const string View = "shifts.view";
    }

    /// <summary>Policies of the <c>superadmin</c> permissions.</summary>
    public static class Superadmin
    {
        /// <summary><c>superadmin.access</c></summary>
        public const string Access = "superadmin.access";

        /// <summary><c>superadmin.users</c>: Workora staff accounts (FR-04.9); SuperAdmin only.</summary>
        public const string Users = "superadmin.users";
    }

    /// <summary>Policies of the <c>tasks</c> permissions.</summary>
    public static class Tasks
    {
        /// <summary><c>tasks.create</c></summary>
        public const string Create = "tasks.create";

        /// <summary><c>tasks.view</c></summary>
        public const string View = "tasks.view";
    }

    /// <summary>Policies of the <c>tenant</c> permissions.</summary>
    public static class Tenant
    {
        /// <summary><c>tenant.manage</c></summary>
        public const string Manage = "tenant.manage";
    }

    /// <summary>Policies of the <c>training</c> permissions.</summary>
    public static class Training
    {
        /// <summary><c>training.manage</c></summary>
        public const string Manage = "training.manage";

        /// <summary><c>training.view</c></summary>
        public const string View = "training.view";
    }

    /// <summary>Policies of the <c>users</c> permissions.</summary>
    public static class Users
    {
        /// <summary><c>users.activate</c></summary>
        public const string Activate = "users.activate";

        /// <summary><c>users.assign-roles</c></summary>
        public const string AssignRoles = "users.assign-roles";

        /// <summary><c>users.create</c></summary>
        public const string Create = "users.create";

        /// <summary><c>users.deactivate</c></summary>
        public const string Deactivate = "users.deactivate";

        /// <summary><c>users.delete</c></summary>
        public const string Delete = "users.delete";

        /// <summary><c>users.manage</c></summary>
        public const string Manage = "users.manage";

        /// <summary><c>users.reset-password</c></summary>
        public const string ResetPassword = "users.reset-password";

        /// <summary><c>users.update</c></summary>
        public const string Update = "users.update";

        /// <summary><c>users.view</c></summary>
        public const string View = "users.view";
    }
}
