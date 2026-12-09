'use client';

import { BellRing, Send, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { when } from '@/features/audit/format';
import { currentSubscription, deviceLabel, pushSupported, subscribe, subscriptionBody } from '../browser';
import { usePushConfig, usePushDevices } from '../hooks/usePush';
import { PushMessages as Msg } from '../messages';
import { pushService } from '../services/push.service';
import type { PushState } from '../types';

/** Turns push notifications on or off for this browser, sends a test and lists the person's devices (FR-37.2). */
export function PushCard() {
  const config = usePushConfig();
  const devices = usePushDevices();
  const [endpoint, setEndpoint] = useState<string | null | undefined>(undefined);
  const [busy, setBusy] = useState<'on' | 'off' | 'test' | number | null>(null);

  useEffect(() => {
    let live = true;
    currentSubscription().then((s) => { if (live) setEndpoint(s?.endpoint ?? null); }).catch(() => { if (live) setEndpoint(null); });
    return () => { live = false; };
  }, []);

  if (config.isLoading || endpoint === undefined) return <Skeleton className="h-32" />;
  const cfg = config.data;
  const list = devices.data ?? [];
  const thisDevice = endpoint ? list.find((d) => d.endpoint === endpoint) : undefined;
  const state: PushState = !pushSupported() ? 'unsupported' : !cfg?.available || !cfg.publicKey ? 'unavailable' : !cfg.companyEnabled ? 'company-off'
    : typeof Notification !== 'undefined' && Notification.permission === 'denied' ? 'denied' : thisDevice ? 'on' : 'off';

  const run = async (what: 'on' | 'off' | 'test' | number, failed: string, act: () => Promise<string | undefined>) => {
    setBusy(what);
    try {
      const message = await act();
      if (message) toast.success(message);
      await devices.mutate();
    } catch (e) {
      toast.error(ApiError.from(e).message || failed);
    } finally {
      setBusy(null);
    }
  };

  const turnOn = () => run('on', Msg.TurnOnFailed, async () => {
    const sub = await subscribe(cfg!.publicKey!);
    if (!sub) { toast.error(Msg.States.denied); return undefined; }
    const res = await pushService.subscribe(subscriptionBody(sub, deviceLabel(navigator.userAgent, Msg.UnknownDevice)));
    if (!res.isSuccess) throw new ApiError(res.message || Msg.TurnOnFailed, 400);
    setEndpoint(sub.endpoint);
    return res.message ?? undefined;
  });

  const turnOff = () => run('off', Msg.TurnOffFailed, async () => {
    const sub = await currentSubscription();
    if (sub) {
      await pushService.unsubscribe(sub.endpoint);
      await sub.unsubscribe();
    }
    setEndpoint(null);
    return Msg.States.off;
  });

  const test = () => run('test', Msg.TestFailed, async () => {
    const res = await pushService.test();
    if (!res.isSuccess) throw new ApiError(res.message || Msg.TestFailed, 400);
    return res.message ?? undefined;
  });

  const remove = (id: number) => run(id, Msg.RemoveFailed, async () => {
    const res = await pushService.remove(id);
    if (!res.isSuccess) throw new ApiError(res.message || Msg.RemoveFailed, 400);
    if (list.find((d) => d.id === id)?.endpoint === endpoint) {
      await (await currentSubscription())?.unsubscribe();
      setEndpoint(null);
    }
    return res.message ?? undefined;
  });

  return (
    <Card>
      <CardHeader title={Msg.Title} description={Msg.Intro}
        actions={<Badge tone={state === 'on' ? 'success' : state === 'off' ? 'neutral' : 'warning'}>{state === 'on' ? 'On' : 'Off'}</Badge>} />
      <div className="space-y-4 p-4">
        <p className="text-sm text-slate-600 dark:text-slate-400">{Msg.States[state]}</p>
        <div className="flex flex-wrap gap-2">
          {state === 'off' && <Button loading={busy === 'on'} onClick={turnOn}><BellRing className="h-4 w-4" aria-hidden /> {Msg.TurnOn}</Button>}
          {state === 'on' && <Button variant="secondary" loading={busy === 'off'} onClick={turnOff}>{Msg.TurnOff}</Button>}
          {cfg?.available && list.length > 0 && (
            <Button variant="secondary" loading={busy === 'test'} onClick={test}><Send className="h-4 w-4" aria-hidden /> {Msg.SendTest}</Button>
          )}
        </div>
        {cfg?.available && (
          <div>
            <h3 className="mb-2 text-sm font-medium text-slate-900 dark:text-slate-100">{Msg.Devices}</h3>
            {list.length === 0 ? <p className="text-sm text-slate-500">{Msg.NoDevices}</p> : (
              <ul className="divide-y divide-slate-100 rounded-md border border-slate-200 dark:divide-slate-800 dark:border-slate-800">
                {list.map((d) => (
                  <li key={d.id} className="flex items-center gap-3 px-3 py-2 text-sm">
                    <span className="min-w-0 flex-1">
                      <span className="block font-medium text-slate-900 dark:text-slate-100">{d.label ?? Msg.UnknownDevice}
                        {d.endpoint === endpoint && <Badge tone="info" className="ml-2">{Msg.ThisDevice}</Badge>}</span>
                      <span className="block text-xs text-slate-500">{Msg.Since(when(d.subscribedAt))}</span>
                    </span>
                    <Button variant="ghost" size="sm" loading={busy === d.id} onClick={() => remove(d.id)} aria-label={`${Msg.Remove} ${d.label ?? ''}`}>
                      <Trash2 className="h-4 w-4" aria-hidden /> {Msg.Remove}
                    </Button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        )}
      </div>
    </Card>
  );
}
