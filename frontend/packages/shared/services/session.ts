import { refreshAccessToken } from '../lib/axios';
import { authService } from './auth.service';
import { useSessionStore } from '../store/session.store';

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

/** Reloads /auth/me (after a company switch or plan change). */
export async function reloadMe() {
  const me = await authService.me();
  useSessionStore.getState().setMe(me);
  return me;
}
