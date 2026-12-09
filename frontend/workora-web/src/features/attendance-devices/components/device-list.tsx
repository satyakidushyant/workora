'use client';

import { KeyRound, Pencil, Plus, Power } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { when } from '@/features/audit/format';
import { useAttendanceDevices, useRefreshDevices } from '../hooks/useAttendanceDevices';
import { DeviceMessages as Msg } from '../messages';
import { attendanceDevicesService as svc } from '../services/attendance-devices.service';
import type { AttendanceDevice, IssuedDeviceKey } from '../types';
import { DeviceFormModal } from './device-form-modal';
import { DeviceKeyModal } from './device-key-modal';

type Pending = { kind: 'key' | 'off'; device: AttendanceDevice };

/** The company's devices: add, edit, issue a new key, turn off and on. */
export function DeviceList() {
  const { data, error, isLoading, mutate } = useAttendanceDevices();
  const refresh = useRefreshDevices();
  const [editing, setEditing] = useState<{ device: AttendanceDevice | null } | null>(null);
  const [issued, setIssued] = useState<IssuedDeviceKey | null>(null);
  const [pending, setPending] = useState<Pending | null>(null);

  const run = async (action: () => Promise<unknown>, success?: string) => {
    try {
      await action();
      if (success) toast.success(success);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message || Msg.ActionFailed);
    }
  };

  const confirm = async () => {
    if (!pending) return;
    const { kind, device } = pending;
    if (kind === 'key') await run(async () => setIssued(await svc.rotateKey(device.id)));
    else await run(() => svc.setActive(device.id, false), Msg.TurnedOff);
  };

  const columns: Column<AttendanceDevice>[] = [
    { key: 'name', header: Msg.Name, cell: (d) => (
      <div className="min-w-0">
        <p className="truncate font-medium text-slate-900 dark:text-slate-100">{d.name}</p>
        <p className="truncate text-xs text-slate-500">{[d.serialNumber, d.branchName].filter(Boolean).join(' · ') || '—'}</p>
      </div>
    ) },
    { key: 'key', header: Msg.Key, cell: (d) => <code className="font-mono text-xs text-slate-600 dark:text-slate-400">wkd_{d.keyPrefix}_…</code> },
    { key: 'seen', header: Msg.LastSeen, cell: (d) => <span className="whitespace-nowrap text-sm tabular-nums">{d.lastSeenAt ? when(d.lastSeenAt) : Msg.Never}</span> },
    { key: 'punch', header: Msg.LastPunch, cell: (d) => <span className="whitespace-nowrap text-sm tabular-nums">{d.lastPunchAt ? when(d.lastPunchAt) : '—'}</span> },
    { key: 'status', header: Msg.Status, cell: (d) => <Badge tone={d.isActive ? 'success' : 'neutral'}>{d.isActive ? Msg.On : Msg.Off}</Badge> },
    { key: 'actions', header: '', className: 'text-right', cell: (d) => (
      <div className="flex justify-end gap-1">
        <Button size="sm" variant="ghost" onClick={() => setEditing({ device: d })}><Pencil className="h-4 w-4" aria-hidden /> {Msg.Edit}</Button>
        <Button size="sm" variant="ghost" onClick={() => setPending({ kind: 'key', device: d })}><KeyRound className="h-4 w-4" aria-hidden /> {Msg.NewKey}</Button>
        {d.isActive
          ? <Button size="sm" variant="ghost" onClick={() => setPending({ kind: 'off', device: d })}><Power className="h-4 w-4" aria-hidden /> {Msg.TurnOff}</Button>
          : <Button size="sm" variant="ghost" onClick={() => void run(() => svc.setActive(d.id, true), Msg.TurnedOn)}><Power className="h-4 w-4" aria-hidden /> {Msg.TurnOn}</Button>}
      </div>
    ) },
  ];

  return (
    <Card>
      <CardHeader title={Msg.TabDevices} actions={<Button size="sm" onClick={() => setEditing({ device: null })}><Plus className="h-4 w-4" aria-hidden /> {Msg.AddDevice}</Button>} />
      <DataTable columns={columns} rows={data} rowKey={(d) => d.uuid} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        empty={<EmptyState title={Msg.NoDevices} description={Msg.NoDevicesHint} />} />
      <DeviceFormModal open={!!editing} device={editing?.device ?? null} onOpenChange={(v) => !v && setEditing(null)} onIssued={setIssued} />
      <DeviceKeyModal issued={issued} onClose={() => setIssued(null)} />
      <ConfirmModal open={!!pending} onOpenChange={(v) => !v && setPending(null)}
        title={pending ? (pending.kind === 'key' ? Msg.NewKeyTitle(pending.device.name) : Msg.TurnOffTitle(pending.device.name)) : ''}
        description={pending?.kind === 'key' ? Msg.NewKeyBody : Msg.TurnOffBody}
        confirmLabel={pending?.kind === 'key' ? Msg.NewKey : Msg.TurnOff} danger={pending?.kind === 'off'} onConfirm={confirm} />
    </Card>
  );
}
