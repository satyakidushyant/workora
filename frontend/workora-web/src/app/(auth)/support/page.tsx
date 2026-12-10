'use client';

import { useEffect, useRef, useState } from 'react';
import { Spinner } from '@workora/shared/components/ui/feedback';
import { api, sessionCall } from '@workora/shared/lib/axios';
import { ApiError } from '@workora/shared/lib/api-error';
import { ADMIN_APP_URL, SupportMessages as M } from '@/features/support/messages';

/**
 * Start of a support session (FR-AC.5). The admin app opens `/support#code=…`: the code is in the fragment, so it never
 * reaches a server log. It is exchanged once for this browser's own session, then the page goes to the dashboard.
 */
export default function SupportStartPage() {
  const [error, setError] = useState<string | null>(null);
  const started = useRef(false);

  useEffect(() => {
    if (started.current) return;
    started.current = true;
    const code = new URLSearchParams(window.location.hash.slice(1)).get('code');
    history.replaceState(null, '', '/support');
    if (!code) {
      setError(M.NoCode);
      return;
    }
    api.post('/api/session/support', { code }, sessionCall)
      .then(() => window.location.replace('/app/dashboard'))
      .catch((e) => setError(ApiError.from(e).message));
  }, []);

  if (!error) {
    return <div className="flex items-center justify-center gap-3 py-10 text-sm text-slate-600"><Spinner /> {M.Starting}</div>;
  }
  return (
    <div className="space-y-4 text-sm">
      <h1 className="text-lg font-semibold text-slate-900 dark:text-slate-100">{M.StartFailed}</h1>
      <p className="text-slate-600 dark:text-slate-400">{error}</p>
      <a className="font-medium text-brand-600 hover:underline" href={`${ADMIN_APP_URL}/organizations`}>{M.BackToAdmin}</a>
    </div>
  );
}
