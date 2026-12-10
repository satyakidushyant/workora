import 'server-only';
import { createSessionHandlers } from '@workora/shared/lib/server/session';

/** Tenant portal session: its own cookies, organization accounts only. */
export const session = createSessionHandlers({
  cookiePrefix: 'wk',
  userType: 'tenant',
  allowSupport: true,
  wrongAppMessage: 'This is a Workora staff account. Sign in to the Workora admin panel instead.',
});
