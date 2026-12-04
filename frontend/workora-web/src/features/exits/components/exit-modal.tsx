'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshExits } from '../hooks/useExits';
import { ExitMessages as Msg, ExitStatusLabels, ExitTypeLabels } from '../messages';
import { exitsService as svc } from '../services/exits.service';
import type { EmployeeExit } from '../types';
import { ExitChecklist } from './exit-checklist';
import { ExitStatusBadge } from './exit-status';

type Action = 'accept' | 'withdraw' | 'complete';

/** An exit: its dates and trail, the clearance, the assets still out, and HR's accept, withdraw and complete. */
export function ExitModal({ exit: x, onOpenChange }: { exit: EmployeeExit | null; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshExits();
  const [lastDay, setLastDay] = useState('');
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState<Action | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [noteError, setNoteError] = useState<string | null>(null);
  const id = x?.id;

  useEffect(() => {
    if (id) { setNote(''); setFormError(null); setNoteError(null); }
  }, [id]);
  useEffect(() => {
    if (x) setLastDay(x.lastWorkingDay);
  }, [x]);

  if (!x) return null;

  const act = async (what: Action) => {
    setFormError(null);
    setNoteError(null);
    if (what === 'withdraw' && !note.trim()) { setNoteError(Msg.EnterNote); return; }
    if (note.length > 500) { setNoteError(Msg.TooLong); return; }
    setBusy(what);
    try {
      if (what === 'accept') await svc.accept(x.id, lastDay, note.trim() || undefined);
      else if (what === 'withdraw') await svc.withdraw(x.id, note.trim());
      else await svc.complete(x.id);
      toast.success({ accept: Msg.Accepted, withdraw: Msg.Withdrawn, complete: Msg.Completed }[what]);
      await refresh();
      if (what !== 'accept') onOpenChange(false);
      else setNote('');
    } catch (e) {
      setFormError(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const when = (iso: string) => formatDate(iso.slice(0, 10));
  const open = x.status === 1 || x.status === 2;

  return (
    <Modal open onOpenChange={onOpenChange} title={`${x.employeeName} · ${ExitTypeLabels[x.type]}`}
      description={<span className="flex items-center gap-2">{x.employeeCode}{x.departmentName ? ` · ${x.departmentName}` : ''} <ExitStatusBadge status={x.status} /></span>}
      footer={<>
        {x.canWithdraw && <Button variant="ghost" onClick={() => act('withdraw')} loading={busy === 'withdraw'} disabled={!!busy}>{Msg.Withdraw}</Button>}
        {x.canAccept && <Button onClick={() => act('accept')} loading={busy === 'accept'} disabled={!!busy || !lastDay}>{Msg.Accept}</Button>}
        {x.status === 2 && x.canWithdraw && (
          <Button onClick={() => act('complete')} loading={busy === 'complete'} disabled={!!busy || !x.canComplete} title={x.completeBlockedBy ?? undefined}>{Msg.Complete}</Button>
        )}
        {!x.canWithdraw && <Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Close}</Button>}
      </>}>
      <div className="space-y-4">
        {formError && <Alert tone="danger" title={formError} />}
        <dl className="grid grid-cols-2 gap-3 text-sm">
          <div><dt className="text-slate-500">{Msg.LastDay}</dt><dd className="font-medium text-slate-900 dark:text-slate-100">{formatDate(x.lastWorkingDay)}</dd></div>
          {x.requestedLastDay !== x.lastWorkingDay && (
            <div><dt className="text-slate-500">{Msg.RequestedDay}</dt><dd className="text-slate-900 dark:text-slate-100">{formatDate(x.requestedLastDay)}</dd></div>
          )}
          <div className="col-span-2"><dt className="text-slate-500">{Msg.Reason}</dt><dd className="text-slate-900 dark:text-slate-100">{x.reason}</dd></div>
        </dl>
        <ul className="space-y-1 text-xs text-slate-500">
          <li>{Msg.SubmittedBy(x.submittedByName, when(x.submittedAt))}</li>
          {x.acceptedByName && x.acceptedAt && <li>{Msg.AcceptedBy(x.acceptedByName, when(x.acceptedAt))}{x.hrNote && x.status !== 4 ? `: ${x.hrNote}` : ''}</li>}
          {x.closedByName && x.closedAt && <li>{Msg.ClosedBy(ExitStatusLabels[x.status], x.closedByName, when(x.closedAt))}{x.hrNote && x.status === 4 ? `: ${x.hrNote}` : ''}</li>}
        </ul>
        {x.status !== 4 && (
          <section className="space-y-2">
            <h3 className="text-sm font-medium text-slate-900 dark:text-slate-100">{Msg.Clearance} <span className="font-normal text-slate-500">{Msg.Steps(x.stepsDone, x.items.length)}</span></h3>
            <ExitChecklist exit={x} />
          </section>
        )}
        {open && (
          <section className="space-y-1 text-sm">
            <h3 className="font-medium text-slate-900 dark:text-slate-100">{Msg.AssetsOut}</h3>
            {x.assetsOut.length === 0 ? <p className="text-slate-500">{Msg.NoAssetsOut}</p> : (
              <>
                <ul className="list-inside list-disc text-slate-700 dark:text-slate-300">
                  {x.assetsOut.map((a) => <li key={a.assetId}>{a.name} <span className="text-slate-500">({a.assetTag}, {a.category})</span></li>)}
                </ul>
                <p className="text-xs text-slate-500">{Msg.ReturnOnAssets}</p>
              </>
            )}
          </section>
        )}
        {x.status === 2 && x.completeBlockedBy && x.canWithdraw && <Alert tone="info" title={x.completeBlockedBy} />}
        {x.canAccept && (
          <Field label={Msg.LastDay} htmlFor="exit-lastday">
            <Input id="exit-lastday" type="date" value={lastDay} onChange={(e) => setLastDay(e.target.value)} />
          </Field>
        )}
        {x.canWithdraw && (
          <Field label={Msg.Note} htmlFor="exit-note" error={noteError ?? undefined} hint={x.canAccept ? `${Msg.NoteOptional} when accepting; needed when withdrawing.` : Msg.WithdrawNote}>
            <Textarea id="exit-note" rows={2} value={note} aria-invalid={!!noteError} onChange={(e) => setNote(e.target.value)} />
          </Field>
        )}
      </div>
    </Modal>
  );
}
