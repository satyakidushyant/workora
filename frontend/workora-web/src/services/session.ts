import { refreshAccessToken } from '@/lib/axios';
import { clearDataCache } from '@/lib/navigation';
import { authService } from '@/services/auth.service';
import { useSessionStore } from '@/store/session.store';
import { useSupportModeStore } from '@/store/support-mode.store';

let bootInFlight: Promise<void> | null = null;

/**
 * Restores the session after a page load: refresh token cookie → access token → /auth/me.
 * Throws when there is no valid session.
 */
export function bootstrapSession(): Promise<void> {
  const state = useSessionStore.getState();
  if (state.status === 'ready' && state.me) return Promise.resolve();
  bootInFlight ??= (async () => {
    useSessionStore.getState().setStatus('loading');
    const token = state.accessToken ?? (await refreshAccessToken());
    const me = await authService.me();
    useSessionStore.getState().setSession(token, me);
  })()
    .catch((error) => {
      useSessionStore.getState().clear();
      throw error;
    })
    .finally(() => {
      bootInFlight = null;
    });
  return bootInFlight;
}

/** Reloads /auth/me (after a company switch, entering support mode, plan changes). */
export async function reloadMe() {
  const me = await authService.me();
  useSessionStore.getState().setMe(me);
  return me;
}

/** Switches the active company: new token for that company, empty data cache, fresh /auth/me. */
export async function switchCompany(companyUuid: string) {
  const support = useSupportModeStore.getState();
  if (support.active) {
    support.setCompany(companyUuid);
  } else {
    const tokens = await authService.switchCompany(companyUuid);
    useSessionStore.getState().setToken(tokens.accessToken);
  }
  clearDataCache();
  return reloadMe();
}
