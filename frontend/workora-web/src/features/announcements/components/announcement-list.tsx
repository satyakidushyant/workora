'use client';

import { Pencil, Pin, Plus, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { localToday } from '@/lib/dates';
import { announcementState } from '../format';
import { useAnnouncements, useRefreshAnnouncements } from '../hooks/useAnnouncements';
import { AnnouncementMessages as Msg } from '../messages';
import { announcementsService as svc } from '../services/announcements.service';
import type { Announcement } from '../types';

type Errors = Partial<Record<'title' | 'body' | 'startsOn' | 'endsOn' | 'branchId' | 'form', string>>;

/** Maps the API's field errors (Title, Body, StartsOn...) onto the form. */
function fieldErrors(e: ApiError): Errors {
  const out: Errors = {};
  for (const [k, v] of Object.entries(e.fieldErrors ?? {})) {
    const key = (k.charAt(0).toLowerCase() + k.slice(1)) as keyof Errors;
    out[key in { title: 1, body: 1, startsOn: 1, endsOn: 1, branchId: 1 } ? key : 'form'] = Array.isArray(v) ? v[0] : String(v);
  }
  if (!Object.keys(out).length) out.form = e.message || Msg.SaveFailed;
  return out;
}

function AnnouncementModal({ open, item, onOpenChange }: { open: boolean; item: Announcement | null; onOpenChange: (v: boolean) => void }) {
  const { data: branches } = useLookup('branches');
  const refresh = useRefreshAnnouncements();
  const [f, setF] = useState({ title: '', body: '', branchId: '', startsOn: '', endsOn: '', isPinned: false });
  const [errors, setErrors] = useState<Errors>({});
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!open) return;
    setF({ title: item?.title ?? '', body: item?.body ?? '', branchId: item?.branchId ? String(item.branchId) : '', startsOn: item?.startsOn ?? localToday(), endsOn: item?.endsOn ?? '', isPinned: item?.isPinned ?? false });
    setErrors({});
  }, [open, item]);

  const save = async () => {
    const e: Errors = {};
    if (f.title.trim().length < 2) e.title = Msg.TitleRequired;
    if (!f.body.trim()) e.body = Msg.BodyRequired;
    if (!f.startsOn) e.startsOn = Msg.StartsRequired;
    if (f.endsOn && f.startsOn && f.endsOn < f.startsOn) e.endsOn = Msg.EndsBeforeStart;
    setErrors(e);
    if (Object.keys(e).length) return;
    setSaving(true);
    const input = { title: f.title.trim(), body: f.body.trim(), branchId: f.branchId ? Number(f.branchId) : null, startsOn: f.startsOn, endsOn: f.endsOn || null, isPinned: f.isPinned };
    try {
      if (item) await svc.update(item.uuid, input);
      else await svc.create(input);
      toast.success(Msg.Saved);
      await refresh();
      onOpenChange(false);
    } catch (err) {
      setErrors(fieldErrors(ApiError.from(err)));
    } finally {
      setSaving(false);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={item ? Msg.Edit : Msg.Add}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button type="submit" form="ann-form" loading={saving}>{Msg.Save}</Button></>}>
      <form id="ann-form" noValidate className="grid gap-4" onSubmit={(e) => { e.preventDefault(); void save(); }}>
        {errors.form && <p role="alert" className="text-sm text-red-600">{errors.form}</p>}
        <Field label={Msg.FieldTitle} htmlFor="ann-title" error={errors.title}>
          <Input id="ann-title" maxLength={150} value={f.title} aria-invalid={!!errors.title} onChange={(e) => setF({ ...f, title: e.target.value })} />
        </Field>
        <Field label={Msg.FieldBody} htmlFor="ann-body" error={errors.body} hint={`${f.body.length}/2000`}>
          <Textarea id="ann-body" rows={5} maxLength={2000} value={f.body} aria-invalid={!!errors.body} onChange={(e) => setF({ ...f, body: e.target.value })} />
        </Field>
        <Field label={Msg.FieldBranch} htmlFor="ann-branch" error={errors.branchId}>
          <Select id="ann-branch" value={f.branchId} onChange={(e) => setF({ ...f, branchId: e.target.value })}>
            <option value="">{Msg.WholeCompany}</option>
            {branches?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </Select>
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label={Msg.FieldStarts} htmlFor="ann-start" error={errors.startsOn}>
            <Input id="ann-start" type="date" value={f.startsOn} aria-invalid={!!errors.startsOn} onChange={(e) => setF({ ...f, startsOn: e.target.value })} />
          </Field>
          <Field label={Msg.FieldEnds} htmlFor="ann-end" error={errors.endsOn} hint={Msg.EndsHint}>
            <Input id="ann-end" type="date" value={f.endsOn} min={f.startsOn || undefined} aria-invalid={!!errors.endsOn} onChange={(e) => setF({ ...f, endsOn: e.target.value })} />
          </Field>
        </div>
        <Checkbox label={Msg.Pin} checked={f.isPinned} onChange={(e) => setF({ ...f, isPinned: e.target.checked })} />
      </form>
    </Modal>
  );
}

const stateBadge = { live: ['success', Msg.Live], scheduled: ['info', Msg.Scheduled], ended: ['neutral', Msg.Ended] } as const;

/** HR's list of announcements with add, edit and delete. */
export function AnnouncementList() {
  const { data, error, isLoading, mutate } = useAnnouncements();
  const refresh = useRefreshAnnouncements();
  const [editing, setEditing] = useState<Announcement | null>(null);
  const [open, setOpen] = useState(false);
  const [deleting, setDeleting] = useState<Announcement | null>(null);
  const today = localToday();

  return (
    <div className="space-y-4">
      <div className="flex justify-end"><Button onClick={() => { setEditing(null); setOpen(true); }}><Plus className="h-4 w-4" aria-hidden /> {Msg.Add}</Button></div>
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} />
        : isLoading || !data ? <div className="space-y-3">{[0, 1].map((i) => <Skeleton key={i} className="h-28" />)}</div>
        : data.length === 0 ? <Card><EmptyState title={Msg.Empty} description={Msg.EmptyHint} /></Card>
        : (
          <ul className="space-y-3">
            {data.map((a) => {
              const [tone, label] = stateBadge[announcementState(a, today)];
              return (
                <li key={a.uuid}>
                  <Card className="p-5">
                    <div className="flex flex-wrap items-start gap-3">
                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-center gap-2">
                          {a.isPinned && <Pin className="h-4 w-4 text-slate-500" aria-label={Msg.Pinned} />}
                          <h3 className="font-medium text-slate-900 dark:text-slate-100">{a.title}</h3>
                          <Badge tone={tone}>{label}</Badge>
                        </div>
                        <p className="mt-1 text-xs text-slate-500">
                          {a.branchName ?? Msg.WholeCompany} · {formatDate(a.startsOn, 'dd MMM yyyy')}{a.endsOn ? ` – ${formatDate(a.endsOn, 'dd MMM yyyy')}` : ' onwards'}
                          {a.createdByName ? ` · ${a.createdByName}` : ''}
                        </p>
                        <p className="mt-2 whitespace-pre-line text-sm text-slate-700 dark:text-slate-300">{a.body}</p>
                      </div>
                      <div className="flex gap-1">
                        <Button size="sm" variant="ghost" aria-label={`Edit ${a.title}`} onClick={() => { setEditing(a); setOpen(true); }}><Pencil className="h-4 w-4" /></Button>
                        <Button size="sm" variant="ghost" aria-label={`Delete ${a.title}`} onClick={() => setDeleting(a)}><Trash2 className="h-4 w-4" /></Button>
                      </div>
                    </div>
                  </Card>
                </li>
              );
            })}
          </ul>
        )}
      <AnnouncementModal open={open} item={editing} onOpenChange={setOpen} />
      <ConfirmModal open={!!deleting} onOpenChange={(v) => !v && setDeleting(null)} title={deleting ? Msg.DeleteTitle(deleting.title) : ''} description={Msg.DeleteBody} confirmLabel="Delete" danger
        onConfirm={async () => {
          try {
            await svc.remove(deleting!.uuid);
            toast.success(Msg.Deleted);
            await refresh();
          } catch (e) {
            toast.error(ApiError.from(e).message);
            throw e;
          }
        }} />
    </div>
  );
}
