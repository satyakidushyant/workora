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
