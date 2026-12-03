import { useSessionStore } from '@/store/session.store';
import { useSupportModeStore } from '@/store/support-mode.store';

/** Uuid of the company the data belongs to: the token's company, or the support-mode company. */
export function useActiveCompanyUuid(): string {
  const me = useSessionStore((s) => s.me);
  const support = useSupportModeStore((s) => s.target);
  return me?.activeCompany?.uuid ?? support?.companyUuid ?? support?.tenantUuid ?? 'none';
}
