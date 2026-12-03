/**
 * SWR key builders. Tenant data keys start with the active company uuid, so data of one company can never be
 * served to another after a switch (Comprehensive Docs §6.2, §8.3).
 */
export const keys = {
  me: () => ['me'] as const,
  employees: (companyUuid: string, q: object) => ['c', companyUuid, 'employees', q] as const,
  employee: (companyUuid: string, id: string) => ['c', companyUuid, 'employee', id] as const,
  directReports: (companyUuid: string, id: number) => ['c', companyUuid, 'direct-reports', id] as const,
  lookups: (companyUuid: string, kind: 'departments' | 'designations' | 'branches') => ['c', companyUuid, 'lookup', kind] as const,
  /** The active company's own record (its numeric id is needed by some create commands). */
  company: (companyUuid: string) => ['c', companyUuid, 'company'] as const,
  masters: (companyUuid: string, kind: 'departments' | 'designations' | 'branches', q: object) => ['c', companyUuid, 'masters', kind, q] as const,
  dashboard: (companyUuid: string) => ['c', companyUuid, 'dashboard'] as const,
  shifts: (companyUuid: string, q: object) => ['c', companyUuid, 'shifts', q] as const,
  roster: (companyUuid: string, year: number, month: number) => ['c', companyUuid, 'roster', year, month] as const,
  dailyAttendance: (companyUuid: string, q: object) => ['c', companyUuid, 'attendance-daily', q] as const,
  liveAttendance: (companyUuid: string) => ['c', companyUuid, 'attendance-live'] as const,
  attendanceHistory: (companyUuid: string, employeeId: number, start: string, end: string) =>
    ['c', companyUuid, 'attendance-history', employeeId, start, end] as const,
  attendanceSummary: (companyUuid: string, employeeId: number, year: number, month: number) =>
    ['c', companyUuid, 'attendance-summary', employeeId, year, month] as const,
  corrections: (companyUuid: string, q: object) => ['c', companyUuid, 'attendance-corrections', q] as const,
  leaveRequests: (companyUuid: string, q: object) => ['c', companyUuid, 'leave-requests', q] as const,
  myLeaveRequests: (companyUuid: string, q: object) => ['c', companyUuid, 'leave-my-requests', q] as const,
  leaveBalances: (companyUuid: string, employeeId: number, year: number) => ['c', companyUuid, 'leave-balances', employeeId, year] as const,
  myLeaveBalances: (companyUuid: string, year: number) => ['c', companyUuid, 'leave-my-balances', year] as const,
  leaveTypes: (companyUuid: string) => ['c', companyUuid, 'leave-types'] as const,
  leaveCalendar: (companyUuid: string, start: string, end: string, pending: boolean) => ['c', companyUuid, 'leave-calendar', start, end, pending] as const,
  myToday: (companyUuid: string) => ['c', companyUuid, 'my-today'] as const,
  myAttendance: (companyUuid: string, start: string, end: string) => ['c', companyUuid, 'my-attendance', start, end] as const,
  myAttendanceSummary: (companyUuid: string, year: number, month: number) => ['c', companyUuid, 'my-attendance-summary', year, month] as const,
  myCorrections: (companyUuid: string, q: object) => ['c', companyUuid, 'my-corrections', q] as const,
  myProfile: (companyUuid: string) => ['c', companyUuid, 'my-profile'] as const,
  myPayslips: (companyUuid: string, year: number) => ['c', companyUuid, 'my-payslips', year] as const,
  payrollRuns: (companyUuid: string, q: object) => ['c', companyUuid, 'payroll-runs', q] as const,
  payrollRun: (companyUuid: string, id: number) => ['c', companyUuid, 'payroll-run', id] as const,
  salaryStructures: (companyUuid: string) => ['c', companyUuid, 'payroll-structures'] as const,
  salaryHistory: (companyUuid: string, employeeId: number) => ['c', companyUuid, 'payroll-salary-history', employeeId] as const,
  statutoryReport: (companyUuid: string, year: number, month: number) => ['c', companyUuid, 'compliance-report', year, month] as const,
  taxDeclarations: (companyUuid: string, q: object) => ['c', companyUuid, 'compliance-declarations', q] as const,
  myTaxDeclaration: (companyUuid: string, financialYear: number) => ['c', companyUuid, 'compliance-my-declaration', financialYear] as const,
  tdsStatement: (companyUuid: string, employeeId: number | 'mine', financialYear: number) =>
    ['c', companyUuid, 'compliance-tds', employeeId, financialYear] as const,
  loans: (companyUuid: string, q: object) => ['c', companyUuid, 'loans-list', q] as const,
  loan: (companyUuid: string, id: number) => ['c', companyUuid, 'loans-one', id] as const,
  myLoans: (companyUuid: string) => ['c', companyUuid, 'loans-mine'] as const,
  expenses: (companyUuid: string, q: object) => ['c', companyUuid, 'expenses-list', q] as const,
  myExpenses: (companyUuid: string) => ['c', companyUuid, 'expenses-mine'] as const,
  tenant: (tenantUuid: string) => ['t', tenantUuid, 'profile'] as const,
  supportLog: (tenantUuid: string, page: number) => ['t', tenantUuid, 'support-log', page] as const,
  // Users and roles belong to the organization, not to one company.
  users: (tenantUuid: string, q: object) => ['t', tenantUuid, 'users', q] as const,
  user: (tenantUuid: string, id: number) => ['t', tenantUuid, 'user', id] as const,
  userCompanies: (tenantUuid: string, id: number) => ['t', tenantUuid, 'user-companies', id] as const,
  roles: (tenantUuid: string) => ['t', tenantUuid, 'roles'] as const,
  role: (tenantUuid: string, id: number) => ['t', tenantUuid, 'role', id] as const,
  permissions: (tenantUuid: string) => ['t', tenantUuid, 'permissions'] as const,
};
