/**
 * SWR key builders. Tenant data keys start with the active company uuid, so data of one company can never be
 * served to another after a switch (Comprehensive Docs §6.2, §8.3).
 */
export const keys = {
  me: () => ['me'] as const,
  employees: (companyUuid: string, q: object) => ['c', companyUuid, 'employees', q] as const,
  employee: (companyUuid: string, id: string) => ['c', companyUuid, 'employee', id] as const,
  lookups: (companyUuid: string, kind: 'departments' | 'designations' | 'branches') => ['c', companyUuid, 'lookup', kind] as const,
  dashboard: (companyUuid: string) => ['c', companyUuid, 'dashboard'] as const,
  tenant: (tenantUuid: string) => ['t', tenantUuid, 'profile'] as const,
  supportLog: (tenantUuid: string, page: number) => ['t', tenantUuid, 'support-log', page] as const,
  // Users and roles belong to the organization, not to one company.
  users: (tenantUuid: string, q: object) => ['t', tenantUuid, 'users', q] as const,
  user: (tenantUuid: string, id: number) => ['t', tenantUuid, 'user', id] as const,
  userCompanies: (tenantUuid: string, id: number) => ['t', tenantUuid, 'user-companies', id] as const,
  roles: (tenantUuid: string) => ['t', tenantUuid, 'roles'] as const,
  role: (tenantUuid: string, id: number) => ['t', tenantUuid, 'role', id] as const,
  permissions: (tenantUuid: string) => ['t', tenantUuid, 'permissions'] as const,
  platform: {
    metrics: () => ['p', 'metrics'] as const,
    organizations: (q: object) => ['p', 'organizations', q] as const,
    organization: (uuid: string) => ['p', 'organization', uuid] as const,
    plans: () => ['p', 'plans'] as const,
  },
};
