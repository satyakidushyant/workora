import { useSessionStore } from '@workora/shared/store/session.store';

/** Uuid of the company the data belongs to (the token's company). */
export function useActiveCompanyUuid(): string {
  return useSessionStore((s) => s.me?.activeCompany?.uuid ?? 'none');
}
