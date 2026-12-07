'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { formatMoney } from '@/features/payroll/format';
import { arrearState, changeText } from '../format';
import { useRefreshSalaryRevisions } from '../hooks/useSalaryRevisions';
import { SalaryRevisionMessages as Msg, SalaryRevisionStatusLabels } from '../messages';
import { salaryRevisionsService as svc } from '../services/salary-revisions.service';
import type { SalaryRevision } from '../types';
import { RevisionStatusBadge } from './revision-status';

type Action = 'forward' | 'approve' | 'reject' | 'cancel';

/** A revision with its trail; whoever decides next sends it on, approves or rejects it, and the proposer may withdraw it. */
export function RevisionModal({ revision: r, onOpenChange }: { revision: SalaryRevision | null; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshSalaryRevisions();
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState<Action | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [noteError, setNoteError] = useState<string | null>(null);

  useEffect(() => {
    if (r) { setNote(''); setFormError(null); setNoteError(null); }
  }, [r]);

  if (!r) return null;
  const canAct = r.canForward || r.canApprove || r.canReject;

  const act = async (what: Action) => {
    setFormError(null);
    setNoteError(null);
    if (what === 'reject' && !note.trim()) { setNoteError(Msg.GiveReason); return; }
    if (note.length > 500) { setNoteError(Msg.TooLong); return; }
    setBusy(what);
    try {
      const text = note.trim() || undefined;
      if (what === 'forward') await svc.forward(r.id, text);
      else if (what === 'approve') await svc.approve(r.id, text);
      else if (what === 'reject') await svc.reject(r.id, note.trim());
      else await svc.cancel(r.id);
      toast.success({ forward: Msg.Forwarded, approve: Msg.Approved, reject: Msg.Rejected, cancel: Msg.Withdrawn }[what]);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const when = (iso: string) => formatDate(iso.slice(0, 10));

  return (
    <Modal open onOpenChange={onOpenChange} title={`${r.employeeName} · ${Msg.Title}`}
      description={<span className="flex items-center gap-2">{r.employeeCode}{r.departmentName ? ` · ${r.departmentName}` : ''} <RevisionStatusBadge status={r.status} /></span>}
      footer={<>
        {r.canCancel && <Button variant="ghost" onClick={() => act('cancel')} loading={busy === 'cancel'} disabled={!!busy}>{Msg.Withdraw}</Button>}
        {r.canReject && <Button variant="secondary" onClick={() => act('reject')} loading={busy === 'reject'} disabled={!!busy}>{Msg.Reject}</Button>}
        {r.canForward && <Button onClick={() => act('forward')} loading={busy === 'forward'} disabled={!!busy}>{Msg.Forward}</Button>}
        {r.canApprove && <Button onClick={() => act('approve')} loading={busy === 'approve'} disabled={!!busy}>{Msg.Approve}</Button>}
        {!canAct && !r.canCancel && <Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Close}</Button>}
      </>}>
      <div className="space-y-4">
        {formError && <Alert tone="danger" title={formError} />}
        <dl className="grid grid-cols-2 gap-3 text-sm">
          <div><dt className="text-slate-500">{Msg.Current}</dt><dd className="font-medium tabular-nums text-slate-900 dark:text-slate-100">₹{formatMoney(r.currentSalary)}</dd></div>
          <div><dt className="text-slate-500">{Msg.NewSalary}</dt><dd className="font-medium tabular-nums text-slate-900 dark:text-slate-100">₹{formatMoney(r.newSalary)} <span className="font-normal text-slate-500">{changeText(r)}</span></dd></div>
          <div><dt className="text-slate-500">{Msg.From}</dt><dd className="text-slate-900 dark:text-slate-100">{formatDate(r.effectiveFrom)}</dd></div>
          <div><dt className="text-slate-500">{Msg.Structure}</dt><dd className="text-slate-900 dark:text-slate-100">{r.newStructureName ? Msg.StructureChange(r.currentStructureName, r.newStructureName) : r.currentStructureName}</dd></div>
        </dl>
        <div className="text-sm">
          <p className="text-slate-500">{Msg.Reason}</p>
          <p className="text-slate-900 dark:text-slate-100">{r.reason}</p>
        </div>
        {r.arrears.length > 0 && (
          <div className="text-sm">
            <p className="font-medium text-slate-900 dark:text-slate-100">{Msg.Arrears}</p>
            <p className="mb-2 text-xs text-slate-500">{Msg.ArrearsIntro}</p>
            <table className="w-full text-left text-sm">
              <thead className="text-xs text-slate-500">
                <tr><th className="py-1 font-normal">Month</th><th className="py-1 text-right font-normal">Paid</th><th className="py-1 text-right font-normal">Revised</th><th className="py-1 text-right font-normal">Owed</th><th className="py-1 pl-3 font-normal">State</th></tr>
              </thead>
              <tbody className="tabular-nums">
                {r.arrears.map((a) => (
                  <tr key={`${a.periodYear}-${a.periodMonth}`} className="border-t border-slate-100 dark:border-slate-800">
                    <td className="py-1">{a.month}</td>
                    <td className="py-1 text-right">₹{formatMoney(a.paidGross)}</td>
                    <td className="py-1 text-right">₹{formatMoney(a.revisedGross)}</td>
                    <td className="py-1 text-right font-medium text-slate-900 dark:text-slate-100">₹{formatMoney(a.amount)}</td>
                    <td className="py-1 pl-3 text-xs text-slate-500">{arrearState(a)}</td>
                  </tr>
                ))}
                <tr className="border-t border-slate-200 dark:border-slate-700">
                  <td className="py-1 font-medium" colSpan={3}>{Msg.ArrearsTotal}</td>
                  <td className="py-1 text-right font-medium text-slate-900 dark:text-slate-100">₹{formatMoney(r.arrearsTotal)}</td>
                  <td />
                </tr>
              </tbody>
            </table>
          </div>
        )}
        <ul className="space-y-1 border-t border-slate-100 pt-3 text-xs text-slate-500 dark:border-slate-800">
          <li>{Msg.ProposedBy(r.proposedByName, when(r.proposedAt))}</li>
          {r.hrReviewedByName && r.hrReviewedAt && <li>{Msg.ReviewedBy(r.hrReviewedByName, when(r.hrReviewedAt))}{r.hrNote ? `: ${r.hrNote}` : ''}</li>}
          {r.decidedByName && r.decidedAt && <li>{Msg.DecidedBy(SalaryRevisionStatusLabels[r.status], r.decidedByName, when(r.decidedAt))}{r.decisionNote ? `: ${r.decisionNote}` : ''}</li>}
        </ul>
        {canAct && (
          <Field label={Msg.Note} htmlFor="sr-note" error={noteError ?? undefined} hint={Msg.NoteHint}>
            <Textarea id="sr-note" rows={2} value={note} aria-invalid={!!noteError} onChange={(e) => setNote(e.target.value)} />
          </Field>
        )}
      </div>
    </Modal>
  );
}
