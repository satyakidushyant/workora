'use client';

import { Laptop, LogOut, Smartphone } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { api, signOut } from '../../lib/axios';
import { ApiError, unwrap } from '../../lib/api-error';
import { toast } from '../../store/toast.store';
import type { ApiResponse } from '../../types/api';
import { Badge } from '../ui/badge';
import { Button } from '../ui/button';
import { Card, CardHeader } from '../ui/card';
import { ConfirmModal } from '../ui/confirm-modal';
import { ErrorState } from '../ui/feedback';
import { ago, isMobile, sortSessions, type UserSession } from './sessions';

const base = '/api/v1/auth/sessions';
export const sessionsService = {
  list: async () => unwrap(await api.get<ApiResponse<UserSession[]>>(base, { silent: true })),
  revoke: async (uuid: string) => unwrap(await api.delete<ApiResponse<unknown>>(`${base}/${uuid}`, { silent: true })),
  revokeOthers: async () => unwrap(await api.post<ApiResponse<unknown>>(`${base}/revoke-others`, undefined, { silent: true })),
};

type Pending = { kind: 'one'; session: UserSession } | { kind: 'others' } | null;

/** Where the user is signed in, with sign-out per device and for every other device (FR-03.6). */
export function SessionsCard() {
  const [list, setList] = useState<UserSession[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState<Pending>(null);

  const load = useCallback(async () => {
    setError(null);
    try { setList(sortSessions(await sessionsService.list())); } catch (e) { setError(ApiError.from(e).message); }
  }, []);
  useEffect(() => { void load(); }, [load]);

  const others = (list ?? []).filter((s) => !s.isCurrent).length;
  const confirm = async () => {
    if (!pending) return;
    try {
      if (pending.kind === 'others') {
        await sessionsService.revokeOthers();
        toast.success(others === 1 ? 'Signed out of 1 other device.' : `Signed out of ${others} other devices.`);
      } else if (pending.session.isCurrent) {
        await sessionsService.revoke(pending.session.id);
        await signOut();
        return;
      } else {
        await sessionsService.revoke(pending.session.id);
        toast.success(`Signed out of ${pending.session.device}.`);
      }
      setPending(null);
      await load();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    }
  };

  return (
    <Card>
      <CardHeader
        title="Where you're signed in"
        description="Devices with an active session. Sign out of any you don't recognise, then change your password."
        actions={others > 0 ? <Button size="sm" variant="secondary" onClick={() => setPending({ kind: 'others' })}><LogOut className="h-4 w-4" /> Sign out other devices</Button> : undefined}
      />
      {error ? <ErrorState message={error} onRetry={() => void load()} />
        : !list ? <div className="space-y-2 p-5">{[0, 1].map((i) => <div key={i} className="h-14 animate-pulse rounded-2xl bg-slate-900/[0.04] dark:bg-white/[0.05]" />)}</div>
        : list.length === 0 ? <p className="p-5 text-sm text-slate-500">No active sessions.</p>
        : (
          <ul className="divide-y divide-slate-900/[0.06] dark:divide-white/[0.06]">
            {list.map((s) => {
              const Icon = isMobile(s) ? Smartphone : Laptop;
              return (
                <li key={s.id} className="flex items-center gap-3 px-5 py-3.5">
                  <span className="glass-thin grid h-10 w-10 shrink-0 place-items-center rounded-2xl"><Icon className="h-5 w-5 text-slate-600 dark:text-slate-300" aria-hidden /></span>
                  <span className="min-w-0 flex-1">
                    <span className="flex flex-wrap items-center gap-2 text-sm font-medium text-slate-900 dark:text-slate-100">
                      {s.device}{s.isCurrent && <Badge tone="success">This device</Badge>}
                    </span>
                    <span className="block truncate text-xs text-slate-500" title={s.createdByUserAgent ?? undefined}>
                      {s.isCurrent ? 'Active now' : `Active ${ago(s.lastActiveAt)}`}
                      {s.createdByIp ? ` · ${s.createdByIp}` : ''} · signed in {ago(s.signedInAt)}
                    </span>
                  </span>
                  <Button size="sm" variant="ghost" onClick={() => setPending({ kind: 'one', session: s })}>Sign out</Button>
                </li>
              );
            })}
          </ul>
        )}
      <ConfirmModal
        open={pending !== null}
        onOpenChange={(v) => !v && setPending(null)}
        danger
        title={pending?.kind === 'others' ? 'Sign out other devices?' : pending?.session.isCurrent ? 'Sign out of this device?' : `Sign out of ${pending?.session.device ?? 'this device'}?`}
        description={pending?.kind === 'others'
          ? `Every device except this one will have to sign in again (${others}).`
          : pending?.session.isCurrent ? 'You will go back to the sign-in page.' : 'That device will have to sign in again.'}
        confirmLabel="Sign out"
        onConfirm={confirm}
      />
    </Card>
  );
}
