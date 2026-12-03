'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { localToday } from '@/lib/dates';
import { firstDueMonth } from '../format';
import { useLoan, useRefreshLoans } from '../hooks/useLoans';
import { approveLoanSchema, rejectReasonSchema, type ApproveLoanForm, type RejectReasonForm } from '../schemas/loan.schema';
import { loansService as svc } from '../services/loans.service';
import type { Loan } from '../types';
import { LoanSchedule } from './loan-schedule';
import { LoanStatusBadge } from './loan-status';
import { LoanSummary } from './loan-summary';
import { LoanMessages } from '../messages';

/** A loan with its schedule. Approvers can approve a pending request (with the payout date) or reject it. */
export function LoanReviewModal({ loan, canApprove, onOpenChange }: {
  loan: Loan | null; canApprove: boolean; onOpenChange: (open: boolean) => void;
}) {
  const { data: full } = useLoan(loan?.id ?? null);
  const refresh = useRefreshLoans();
  const [mode, setMode] = useState<'view' | 'reject'>('view');
  const [formError, setFormError] = useState<string | null>(null);
  const approve = useForm<ApproveLoanForm>({ resolver: zodResolver(approveLoanSchema) });
  const reject = useForm<RejectReasonForm>({ resolver: zodResolver(rejectReasonSchema) });
  const payout = approve.watch('disbursementDate');

  useEffect(() => {
    if (!loan) return;
    setMode('view');
    setFormError(null);
    approve.reset({ disbursementDate: localToday() });
    reject.reset({ reason: '' });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [loan]);

  if (!loan) return null;
  const l = full ?? loan;
  const pending = canApprove && l.status === 1;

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

  const footer = !pending ? <Button variant="secondary" onClick={() => onOpenChange(false)}>Close</Button>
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
        {l.status !== 1 && l.status !== 4 && (
          full ? <LoanSchedule schedule={full.schedule} /> : <Skeleton className="h-40" />
        )}
      </div>
    </Modal>
  );
}
