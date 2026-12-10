'use client';

import { LogOut, ShieldAlert } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { useSessionStore } from '@workora/shared/store/session.store';
import { exitSupport } from '../exit-support';
import { SupportMessages as M } from '../messages';

/** Shown on every page of a support session, with Exit (FR-AC.5e). */
export function SupportBanner() {
  const support = useSessionStore((s) => s.support);
  const [leaving, setLeaving] = useState(false);
  if (!support) return null;
  return (
    <div role="status" className="flex flex-wrap items-center gap-x-4 gap-y-2 bg-amber-500 px-4 py-2 text-sm text-slate-950">
      <ShieldAlert className="h-4 w-4 shrink-0" aria-hidden />
      <span className="font-medium">{M.Banner(support.tenantName)}</span>
      <span className="rounded bg-slate-950/10 px-2 py-0.5 text-xs font-semibold" title={support.allowChanges ? M.ChangesHint : undefined}>
        {support.allowChanges ? M.ChangesAllowed : M.ViewOnly}
      </span>
      <span className="min-w-0 flex-1 truncate" title={support.reason}>{M.Reason}: {support.reason}</span>
      <Button size="sm" variant="secondary" loading={leaving} onClick={() => { setLeaving(true); void exitSupport(); }}>
        <LogOut className="h-4 w-4" aria-hidden /> {M.Exit}
      </Button>
    </div>
  );
}
