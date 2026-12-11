'use client';

import { Copy, ExternalLink, Link2, Pencil, Plus, Power } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { when } from '@/features/audit/format';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { useQrPoints, useRefreshQrPoints } from '../hooks/useQrPoints';
import { QrMessages as Msg } from '../messages';
import { displayLink } from '../qr';
import { qrPointsService as svc } from '../services/qr-points.service';
import type { IssuedQrLink, QrPoint } from '../types';

function QrPointFormModal({ open, point, onOpenChange, onIssued }: {
  open: boolean; point: QrPoint | null; onOpenChange: (v: boolean) => void; onIssued: (issued: IssuedQrLink) => void;
}) {
  const { data: branches } = useLookup('branches');
  const refresh = useRefreshQrPoints();
  const [name, setName] = useState('');
  const [branchId, setBranchId] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!open) return;
    setName(point?.name ?? '');
    setBranchId(point?.branchId ? String(point.branchId) : '');
    setError(null);
  }, [open, point]);

  const save = async () => {
    if (!name.trim()) { setError(Msg.NameRequired); return; }
    setSaving(true);
    setError(null);
    const input = { name: name.trim(), branchId: branchId ? Number(branchId) : null };
    try {
      if (point) {
        await svc.update(point.uuid, input);
        toast.success(Msg.Saved);
      } else {
        onIssued(await svc.create(input));
      }
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message || Msg.SaveFailed);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={point ? Msg.Edit : Msg.Add}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button type="submit" form="qr-form" loading={saving}>{Msg.Save}</Button></>}>
      <form id="qr-form" noValidate className="grid gap-4" onSubmit={(e) => { e.preventDefault(); void save(); }}>
        {error && <p role="alert" className="text-sm text-red-600">{error}</p>}
        <Field label={Msg.Name} htmlFor="qr-name">
          <Input id="qr-name" maxLength={100} placeholder={Msg.NamePlaceholder} value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Field label={Msg.Branch} htmlFor="qr-branch" hint={Msg.BranchHint}>
          <Select id="qr-branch" value={branchId} onChange={(e) => setBranchId(e.target.value)}>
            <option value="">{Msg.AnyBranch}</option>
            {branches?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </Select>
        </Field>
      </form>
    </Modal>
  );
}

function QrLinkModal({ issued, onClose }: { issued: IssuedQrLink | null; onClose: () => void }) {
  const link = issued && typeof window !== 'undefined' ? displayLink(window.location.origin, issued.displayKey) : '';
  const copy = async () => {
    try {
      await navigator.clipboard.writeText(link);
      toast.success(Msg.Copied);
    } catch {
      toast.error(Msg.CopyFailed);
    }
  };
  return (
    <Modal open={!!issued} onOpenChange={(v) => !v && onClose()} title={issued ? Msg.LinkTitle(issued.point.name) : ''}
      footer={<Button onClick={onClose}>{Msg.Done}</Button>}>
      {issued && (
        <div className="space-y-3 text-sm text-slate-600 dark:text-slate-400">
          <p className="font-medium text-amber-800 dark:text-amber-300">{Msg.LinkOnce}</p>
          <code className="block break-all rounded-xl bg-slate-900/5 px-3 py-2 font-mono text-xs text-slate-900 dark:bg-white/10 dark:text-slate-100">{link}</code>
          <div className="flex flex-wrap gap-2">
            <Button variant="secondary" size="sm" onClick={() => void copy()}><Copy className="h-4 w-4" aria-hidden /> {Msg.Copy}</Button>
            <Button variant="secondary" size="sm" asChild><a href={link} target="_blank" rel="noopener noreferrer"><ExternalLink className="h-4 w-4" aria-hidden /> {Msg.OpenDisplay}</a></Button>
          </div>
          <p>{Msg.LinkHow}</p>
        </div>
      )}
    </Modal>
  );
}

type Pending = { kind: 'link' | 'off'; point: QrPoint };

/** The company's QR points: add, edit, new display link, turn off and on. */
export function QrPointList() {
  const { data, error, isLoading, mutate } = useQrPoints();
  const refresh = useRefreshQrPoints();
  const [editing, setEditing] = useState<{ point: QrPoint | null } | null>(null);
  const [issued, setIssued] = useState<IssuedQrLink | null>(null);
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
    const { kind, point } = pending;
    if (kind === 'link') await run(async () => setIssued(await svc.newLink(point.uuid)));
    else await run(() => svc.setActive(point.uuid, false), Msg.TurnedOff);
  };

  const columns: Column<QrPoint>[] = [
    { key: 'name', header: Msg.Name, cell: (p) => (
      <div className="min-w-0">
        <p className="truncate font-medium text-slate-900 dark:text-slate-100">{p.name}</p>
        <p className="truncate text-xs text-slate-500">{p.branchName ?? Msg.AnyBranch}</p>
      </div>
    ) },
    { key: 'link', header: Msg.Link, cell: (p) => <code className="font-mono text-xs text-slate-600 dark:text-slate-400">wkq_{p.keyPrefix}_…</code> },
    { key: 'used', header: Msg.LastUsed, cell: (p) => <span className="whitespace-nowrap text-sm tabular-nums">{p.lastUsedAt ? when(p.lastUsedAt) : Msg.Never}</span> },
    { key: 'status', header: Msg.Status, cell: (p) => <Badge tone={p.isActive ? 'success' : 'neutral'}>{p.isActive ? Msg.On : Msg.Off}</Badge> },
    { key: 'actions', header: '', className: 'text-right', cell: (p) => (
      <div className="flex justify-end gap-1">
        <Button size="sm" variant="ghost" onClick={() => setEditing({ point: p })}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>
        <Button size="sm" variant="ghost" onClick={() => setPending({ kind: 'link', point: p })}><Link2 className="h-4 w-4" aria-hidden /> {Msg.NewLink}</Button>
        {p.isActive
          ? <Button size="sm" variant="ghost" onClick={() => setPending({ kind: 'off', point: p })}><Power className="h-4 w-4" aria-hidden /> {Msg.TurnOff}</Button>
          : <Button size="sm" variant="ghost" onClick={() => void run(() => svc.setActive(p.uuid, true), Msg.TurnedOn)}><Power className="h-4 w-4" aria-hidden /> {Msg.TurnOn}</Button>}
      </div>
    ) },
  ];

  return (
    <Card>
      <CardHeader title={Msg.Title} description={Msg.Description}
        actions={<Button size="sm" onClick={() => setEditing({ point: null })}><Plus className="h-4 w-4" aria-hidden /> {Msg.Add}</Button>} />
      <DataTable columns={columns} rows={data} rowKey={(p) => p.uuid} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        empty={<EmptyState title={Msg.None} description={Msg.NoneHint} />} />
      <QrPointFormModal open={!!editing} point={editing?.point ?? null} onOpenChange={(v) => !v && setEditing(null)} onIssued={setIssued} />
      <QrLinkModal issued={issued} onClose={() => setIssued(null)} />
      <ConfirmModal open={!!pending} onOpenChange={(v) => !v && setPending(null)}
        title={pending ? (pending.kind === 'link' ? Msg.NewLinkTitle(pending.point.name) : Msg.TurnOffTitle(pending.point.name)) : ''}
        description={pending?.kind === 'link' ? Msg.NewLinkBody : Msg.TurnOffBody}
        confirmLabel={pending?.kind === 'link' ? Msg.NewLink : Msg.TurnOff} danger={pending?.kind === 'off'} onConfirm={confirm} />
    </Card>
  );
}
