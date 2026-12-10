import { clearDataCache } from '@workora/shared/lib/navigation';
import { authService } from '@workora/shared/services/auth.service';
import { reloadMe } from '@workora/shared/services/session';
import { useSessionStore } from '@workora/shared/store/session.store';

/** Switches the active company: new token for that company, empty data cache, fresh /auth/me. */
export async function switchCompany(companyUuid: string) {
  const tokens = await authService.switchCompany(companyUuid);
  useSessionStore.getState().setToken(tokens.accessToken);
  // In a support session the company travels as a header, so the store's support session changes too.
  if (tokens.support) useSessionStore.getState().setSupport(tokens.support);
  clearDataCache();
  return reloadMe();
}
