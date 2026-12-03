/** Permission codes used by the UI (backend PermissionCatalog). The API remains the authority. */
export const Permissions = {
  SuperAdminAccess: 'superadmin.access',
  TenantSupport: 'superadmin.tenant.support',
  TenantSupportWrite: 'superadmin.tenant.write',
  TenantManage: 'tenant.manage',
  BillingView: 'billing.view',
  CompanyCreate: 'company.create',
  CompanyView: 'company.view',
  CompanyManage: 'company.manage',
  UsersView: 'users.view',
  UsersCreate: 'users.create',
  UsersUpdate: 'users.update',
  UsersDeactivate: 'users.deactivate',
  UsersAssignRoles: 'users.assign-roles',
  UsersManage: 'users.manage',
  RolesView: 'roles.view',
  RolesCreate: 'roles.create',
  RolesUpdate: 'roles.update',
  RolesDelete: 'roles.delete',
  RolesManagePermissions: 'roles.manage-permissions',
  PermissionsView: 'permissions.view',
  DashboardView: 'dashboard.view',
  EmployeesView: 'employees.view',
  EmployeesCreate: 'employees.create',
  EmployeesUpdate: 'employees.update',
  DepartmentsView: 'departments.view',
  DesignationsView: 'designations.view',
  BranchesView: 'branches.view',
  AttendanceView: 'attendance.view',
  LeaveView: 'leave.view',
  PayrollView: 'payroll.view',
  ReportsView: 'reports.view',
  AuditView: 'audit.view',
  SettingsView: 'settings.view',
} as const;

export type PermissionCode = (typeof Permissions)[keyof typeof Permissions];

export const Roles = {
  SuperAdmin: 'SuperAdmin',
  TenantAdmin: 'TenantAdmin',
} as const;
