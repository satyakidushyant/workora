/** SWR key builders for the admin panel. Support-view keys include the organization and the company. */
export const keys = {
  metrics: () => ['p', 'metrics'] as const,
  organizations: (q: object) => ['p', 'organizations', q] as const,
  organization: (uuid: string) => ['p', 'organization', uuid] as const,
  plans: () => ['p', 'plans'] as const,
  settings: () => ['p', 'settings'] as const,
  broadcasts: (page: number, pageSize: number) => ['p', 'broadcasts', page, pageSize] as const,
  staff: (q: object) => ['p', 'staff', q] as const,
  broadcastAudience: (all: boolean, uuids: string[]) => ['p', 'broadcast-audience', all, uuids.join(',')] as const,
  support: {
    companies: (tenantUuid: string) => ['s', tenantUuid, 'companies'] as const,
    employees: (tenantUuid: string, companyUuid: string, q: object) => ['s', tenantUuid, companyUuid, 'employees', q] as const,
    users: (tenantUuid: string, q: object) => ['s', tenantUuid, 'users', q] as const,
    log: (tenantUuid: string, page: number) => ['s', tenantUuid, 'log', page] as const,
    list: (tenantUuid: string, companyUuid: string, path: string, q: object) => ['s', tenantUuid, companyUuid, path, q] as const,
  },
};
