'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatMoney } from '@/features/payroll/format';
import { toast } from '@workora/shared/store/toast.store';
import { localToday } from '@/lib/dates';
import { firstDueMonth } from '../format';
import { useLoan, useRefreshLoans } from '../hooks/useLoans';
import {
  approveLoanSchema, rejectReasonSchema, settleLoanSchema, type ApproveLoanForm, type RejectReasonForm, type SettleLoanForm,
} from '../schemas/loan.schema';
import { loansService as svc } from '../services/loans.service';
import { LoanClosureKind, type Loan } from '../types';
import { LoanSchedule } from './loan-schedule';
import { LoanStatusBadge } from './loan-status';
import { LoanSummary } from './loan-summary';
import { LoanMessages } from '../messages';

/**
 * A loan with its schedule. Approvers can approve a pending request (with the payout date) or reject it, and close an
 * active loan early: paid off in one go or written off.
 */
export function LoanReviewModal({ loan, canApprove, onOpenChange }: {
  loan: Loan | null; canApprove: boolean; onOpenChange: (open: boolean) => void;
}) {
  const { data: full } = useLoan(loan?.id ?? null);
  const refresh = useRefreshLoans();
  const [mode, setMode] = useState<'view' | 'reject' | 'settle'>('view');
  const [formError, setFormError] = useState<string | null>(null);
  const approve = useForm<ApproveLoanForm>({ resolver: zodResolver(approveLoanSchema) });
  const reject = useForm<RejectReasonForm>({ resolver: zodResolver(rejectReasonSchema) });
  const payout = approve.watch('disbursementDate');
  const today = localToday();
  const settle = useForm<SettleLoanForm>({ resolver: zodResolver(settleLoanSchema(loan?.disbursementDate ?? today, today)) });
  const settleKind = settle.watch('kind');

  useEffect(() => {
    if (!loan) return;
    setMode('view');
    setFormError(null);
    approve.reset({ disbursementDate: localToday() });
    reject.reset({ reason: '' });
    settle.reset({ kind: 1, settledOn: localToday(), note: '' });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [loan]);

  if (!loan) return null;
  const l = full ?? loan;
  const pending = canApprove && l.status === 1;
  const closable = canApprove && l.status === 2;

  const done = async (message: string) => {
    toast.success(message);
    await refresh();
    onOpenChange(false);
  };

  const onApprove = async (v: ApproveLoanForm) => {
    setFormError(null);
    try {
      await svc.approve(l.id, v.disbursementDate);
      await done(LoanMessages.LoanApproved);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  const onReject = async (v: RejectReasonForm) => {
    setFormError(null);
    try {
      await svc.reject(l.id, v.reason);
      await done(LoanMessages.LoanRequestRejected);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  const onSettle = async (v: SettleLoanForm) => {
    setFormError(null);
    try {
      await svc.settle(l.id, { kind: v.kind, settledOn: v.settledOn, note: v.note.trim() });
      await done(v.kind === 1 ? LoanMessages.LoanPaidOff : LoanMessages.LoanWrittenOff);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  const footer = closable ? (mode === 'settle' ? <>
      <Button variant="secondary" onClick={() => setMode('view')}>Back</Button>
      <Button type="submit" form="settle-loan" variant={settleKind === 2 ? 'danger' : 'primary'} loading={settle.formState.isSubmitting}>
        {settleKind === 2 ? 'Write off and close' : 'Close as paid off'}
      </Button>
    </> : <>
      <Button variant="secondary" onClick={() => setMode('settle')}>Close loan early</Button>
      <Button onClick={() => onOpenChange(false)}>Done</Button>
    </>)
    : !pending ? <Button variant="secondary" onClick={() => onOpenChange(false)}>Close</Button>
    : mode === 'reject' ? <>
      <Button variant="secondary" onClick={() => setMode('view')}>Back</Button>
      <Button type="submit" form="reject-loan" variant="danger" loading={reject.formState.isSubmitting}>Reject request</Button>
    </> : <>
      <Button variant="secondary" onClick={() => setMode('reject')}>Reject</Button>
      <Button type="submit" form="approve-loan" loading={approve.formState.isSubmitting}>Approve</Button>
    </>;

  return (
    <Modal open onOpenChange={onOpenChange} wide title={`${l.employeeName} · Loan #${l.id}`}
      description={<span className="flex items-center gap-2">{l.employeeCode} <LoanStatusBadge status={l.status} /></span>}
      footer={footer}>
      <div className="space-y-4">
        {formError && <Alert tone="danger" title={formError} />}
        <LoanSummary loan={l} />
        {pending && mode === 'view' && (
          <form id="approve-loan" onSubmit={approve.handleSubmit(onApprove)} noValidate>
            <Field label="Payout date" htmlFor="lr-date" error={approve.formState.errors.disbursementDate?.message}
              hint={payout ? `Repayments are deducted from payroll from ${firstDueMonth(payout)}.` : undefined}>
              <Input id="lr-date" type="date" className="w-48" {...approve.register('disbursementDate')} />
            </Field>
          </form>
        )}
        {pending && mode === 'reject' && (
          <form id="reject-loan" onSubmit={reject.handleSubmit(onReject)} noValidate>
            <Field label="Reason for the employee" htmlFor="lr-reason" error={reject.formState.errors.reason?.message}>
              <Textarea id="lr-reason" rows={2} aria-invalid={!!reject.formState.errors.reason} {...reject.register('reason')} />
            </Field>
          </form>
        )}
        {closable && mode === 'settle' && (
          <form id="settle-loan" onSubmit={settle.handleSubmit(onSettle)} noValidate className="space-y-3">
            <Alert tone="info" title={`${formatMoney(l.remainingBalance)} is outstanding`}>
              Closing the loan stops payroll deducting its instalments. A payroll already calculated for this month needs calculating again.
            </Alert>
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="How it ends" htmlFor="ls-kind" error={settle.formState.errors.kind?.message}>
                <Select id="ls-kind" {...settle.register('kind', { valueAsNumber: true })}>
                  {([1, 2] as const).map((k) => <option key={k} value={k}>{k === 1 ? 'Paid off by the employee' : `${LoanClosureKind[k]} by the company`}</option>)}
                </Select>
              </Field>
              <Field label="Settled on" htmlFor="ls-date" error={settle.formState.errors.settledOn?.message}>
                <Input id="ls-date" type="date" min={l.disbursementDate} max={today} {...settle.register('settledOn')} />
              </Field>
            </div>
            <Field label={settleKind === 2 ? 'Why it is written off' : 'How it was paid (reference, receipt)'} htmlFor="ls-note"
              error={settle.formState.errors.note?.message}>
              <Textarea id="ls-note" rows={2} aria-invalid={!!settle.formState.errors.note} {...settle.register('note')} />
            </Field>
          </form>
        )}
        {l.status !== 1 && l.status !== 4 && (
          full ? <LoanSchedule schedule={full.schedule} /> : <Skeleton className="h-40" />
        )}
      </div>
    </Modal>
  );
}
