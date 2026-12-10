/** Licensable module codes (backend Workora.Shared.Constants.ModuleCodes). */
export const ModuleCodes = {
  Auth: 'AUTH', Users: 'USERS', Roles: 'ROLES', Company: 'COMPANY', Branches: 'BRANCHES', Departments: 'DEPARTMENTS',
  Designations: 'DESIGNATIONS', FinancialYear: 'FINANCIAL_YEAR', Holidays: 'HOLIDAYS', WeeklyOff: 'WEEKLY_OFF',
  Employee: 'EMPLOYEE', Recruitment: 'RECRUITMENT', Onboarding: 'ONBOARDING', Lifecycle: 'LIFECYCLE',
  Attendance: 'ATTENDANCE', Overtime: 'OVERTIME', Regularization: 'REGULARIZATION', Shifts: 'SHIFTS',
  LeaveTypes: 'LEAVE_TYPES', LeaveManagement: 'LEAVE_MGMT', SalaryStructure: 'SALARY_STRUCT', SalaryRevision: 'SALARY_REVISE',
  Loans: 'LOANS', Expenses: 'EXPENSES', FieldTracking: 'FIELD_TRACK', Payroll: 'PAYROLL', Compliance: 'COMPLIANCE',
  Assets: 'ASSETS', Tasks: 'TASKS', Performance: 'PERFORMANCE', Helpdesk: 'HELPDESK', Documents: 'DOCUMENTS',
  Policies: 'POLICIES', WorkoraAi: 'WORKORA_AI', Notifications: 'NOTIFICATIONS', Reports: 'REPORTS',
} as const;

export type ModuleCode = (typeof ModuleCodes)[keyof typeof ModuleCodes];

export const AllModuleCodes: ModuleCode[] = Object.values(ModuleCodes);

/** Modules every organization has whatever its plan (backend ModuleCodes.Core). */
export const CoreModuleCodes: readonly ModuleCode[] = [
  'AUTH', 'USERS', 'ROLES', 'COMPANY', 'BRANCHES', 'DEPARTMENTS', 'DESIGNATIONS', 'FINANCIAL_YEAR', 'HOLIDAYS', 'WEEKLY_OFF',
  'EMPLOYEE', 'NOTIFICATIONS', 'REPORTS',
];

/** Modules a plan may include or leave out. */
export const OptionalModuleCodes: ModuleCode[] = AllModuleCodes.filter((c) => !CoreModuleCodes.includes(c));

/** A readable name for each module. */
export const ModuleLabels: Record<ModuleCode, string> = {
  AUTH: 'Sign-in', USERS: 'Users', ROLES: 'Roles', COMPANY: 'Company', BRANCHES: 'Branches', DEPARTMENTS: 'Departments',
  DESIGNATIONS: 'Designations', FINANCIAL_YEAR: 'Financial years', HOLIDAYS: 'Holidays', WEEKLY_OFF: 'Weekly off',
  EMPLOYEE: 'Employees', RECRUITMENT: 'Recruitment', ONBOARDING: 'Onboarding', LIFECYCLE: 'Transfers, promotions and exits',
  ATTENDANCE: 'Attendance', OVERTIME: 'Overtime', REGULARIZATION: 'Attendance corrections', SHIFTS: 'Shifts and rosters',
  LEAVE_TYPES: 'Leave types', LEAVE_MGMT: 'Leave requests', SALARY_STRUCT: 'Salary structures', SALARY_REVISE: 'Salary revisions',
  LOANS: 'Loans and advances', EXPENSES: 'Expense claims', FIELD_TRACK: 'Field tracking', PAYROLL: 'Payroll',
  COMPLIANCE: 'Statutory compliance', ASSETS: 'Assets', TASKS: 'Tasks', PERFORMANCE: 'Performance', HELPDESK: 'Helpdesk',
  DOCUMENTS: 'Documents', POLICIES: 'Policies', WORKORA_AI: 'Workora AI', NOTIFICATIONS: 'Notifications', REPORTS: 'Reports',
};

/** The readable name of a module code, or the code itself when it is unknown. */
export const moduleLabel = (code: string) => ModuleLabels[code as ModuleCode] ?? code;
