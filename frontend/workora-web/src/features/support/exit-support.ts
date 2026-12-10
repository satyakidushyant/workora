import { api, sessionCall } from '@workora/shared/lib/axios';
import { clearDataCache } from '@workora/shared/lib/navigation';
import { useSessionStore } from '@workora/shared/store/session.store';
import { ADMIN_APP_URL } from './messages';

/**
 * Ends the support session: the session route revokes this session's refresh token (it needs the access token, so the
 * store is cleared only afterwards), drops the cookies, then the browser goes back to the organization in the admin app.
 */
export async function exitSupport() {
  const support = useSessionStore.getState().support;
  await api.post('/api/session/logout', undefined, sessionCall).catch(() => undefined);
  useSessionStore.getState().clear();
  clearDataCache();
  window.location.assign(support ? `${ADMIN_APP_URL}/organizations/${support.tenantUuid}` : '/login');
}
