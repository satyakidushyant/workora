import { useSessionStore } from '@workora/shared/store/session.store';

/** Uuid of the organization the session works in (also in support mode). */
export function useTenantUuid(): string {
  return useSessionStore((s) => s.me?.tenant?.uuid ?? 'none');
}
