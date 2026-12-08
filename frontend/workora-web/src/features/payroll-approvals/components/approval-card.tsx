'use client';

import { CheckCircle2, Clock, Undo2 } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { PayrollApprovalMessages as M } from '../messages';
import { payrollApprovalService as svc } from '../services/payroll-approval.service';
import type { ApprovalStep, RunApprovals } from '../types';

const REASON_MAX = 500;

function StepIcon({ status }: { status: ApprovalStep['status'] }) {
  if (status === 'Signed') return <CheckCircle2 className="h-5 w-5 text-emerald-600 dark:text-emerald-400" aria-hidden />;
  if (status === 'Waiting') return <Clock className="h-5 w-5 text-amber-600 dark:text-amber-400" aria-hidden />;
  return <span className="block h-5 w-5 rounded-full border-2 border-slate-300 dark:border-slate-600" aria-hidden />;
}

const statusTone = { Signed: 'success', Waiting: 'warning', Later: 'neutral' } as const;

/** A run's approval chain: each level with who signed, the level waiting, sending back, and the history. */
export function ApprovalCard({ runId, period, approvals, onChanged }: { runId: number; period: string; approvals: RunApprovals; onChanged: () => Promise<unknown> }) {
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  if (approvals.steps.length === 0 && approvals.history.length === 0) return null;

  const sendBack = async () => {
    if (!reason.trim()) { setError(M.ReasonRequired); return; }
    setBusy(true);
    try {
      await svc.sendBack(runId, reason.trim());
      toast.success(M.SentBack);
      setOpen(false);
      setReason('');
      await onChanged();
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card>
      <CardHeader
        title={M.Card}
        description={M.CardHint}
        actions={approvals.canSendBack && <Button variant="secondary" onClick={() => { setError(null); setOpen(true); }}><Undo2 className="h-4 w-4" /> {M.SendBack}</Button>}
      />
      <CardBody className="space-y-6">
        {approvals.steps.length > 0 && (
          <ol className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5" aria-label={M.Card}>
            {approvals.steps.map((s) => (
              <li key={s.level} className="flex items-start gap-3 rounded-lg border border-slate-200 p-3 dark:border-slate-800">
                <StepIcon status={s.status} />
                <div className="min-w-0">
                  <p className="text-xs text-slate-500">{M.Level(s.level)}</p>
                  <p className="font-medium text-slate-900 dark:text-slate-100">{s.name}</p>
                  <p className="truncate text-xs text-slate-500">{s.roleName}</p>
                  <div className="mt-1.5"><Badge tone={statusTone[s.status]}>{M[s.status]}</Badge></div>
                  {s.signedBy && s.signedAt && <p className="mt-1 text-xs text-slate-500">{M.SignedBy(s.signedBy, formatDate(s.signedAt))}</p>}
                </div>
              </li>
            ))}
          </ol>
        )}
        {approvals.history.length > 0 && (
          <div>
            <h3 className="mb-2 text-sm font-medium text-slate-700 dark:text-slate-300">{M.History}</h3>
            <ul className="space-y-2 text-sm">
              {approvals.history.map((h, i) => (
                <li key={i} className="flex flex-wrap gap-x-2 text-slate-600 dark:text-slate-400">
                  <span className={h.action === 'SentBack' ? 'font-medium text-amber-700 dark:text-amber-400' : 'font-medium text-slate-900 dark:text-slate-100'}>
                    {h.action === 'SentBack' ? M.HistorySentBack(h.levelName) : M.HistoryApproved(h.levelName)}
                  </span>
                  <span>{M.SignedBy(h.by, formatDate(h.at))}</span>
                  {h.comment && <span className="w-full text-slate-500">“{h.comment}”</span>}
                </li>
              ))}
            </ul>
          </div>
        )}
      </CardBody>

      <Modal
        open={open}
        onOpenChange={setOpen}
        title={M.SendBackTitle(period)}
        description={M.SendBackDescription}
        footer={<><Button variant="secondary" onClick={() => setOpen(false)}>Keep it</Button><Button loading={busy} onClick={sendBack}>{M.SendBack}</Button></>}
      >
        <Field label={M.Reason} htmlFor="sb-reason" error={error ?? undefined}>
          <Textarea id="sb-reason" rows={3} maxLength={REASON_MAX} placeholder={M.ReasonPlaceholder} value={reason} onChange={(e) => { setReason(e.target.value); setError(null); }} />
        </Field>
      </Modal>
    </Card>
  );
}
