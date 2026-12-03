import 'server-only';
import { createSessionHandlers } from '@workora/shared/lib/server/session';

/** Admin panel session: its own cookies, platform accounts only. */
export const session = createSessionHandlers({
  cookiePrefix: 'wka',
  userType: 'platform',
  wrongAppMessage: 'This sign-in is for Workora staff. Organization users sign in to the Workora portal.',
});
