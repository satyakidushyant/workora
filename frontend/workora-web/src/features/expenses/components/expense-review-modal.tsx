'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { rejectReasonSchema, type RejectReasonForm } from '@/features/loans/schemas/loan.schema';
import { useRefreshExpenses } from '../hooks/useExpenses';
import { expensesService as svc } from '../services/expenses.service';
import type { ExpenseClaim } from '../types';
import { ExpenseDetails } from './expense-details';
import { ExpenseStatusBadge } from './expense-status';
import { ExpenseMessages } from '../messages';

/** A claim with its receipt. The actions offered come from the server (manager, finance, reject). */
export function ExpenseReviewModal({ claim: c, onOpenChange }: { claim: ExpenseClaim | null; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshExpenses();
  const [mode, setMode] = useState<'view' | 'reject'>('view');
  const [busy, setBusy] = useState<'manager' | 'finance' | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<RejectReasonForm>({ resolver: zodResolver(rejectReasonSchema) });

  useEffect(() => {
    if (c) { setMode('view'); setFormError(null); reset({ reason: '' }); }
  }, [c, reset]);

  if (!c) return null;
  const canAct = c.canManagerApprove || c.canFinanceApprove || c.canReject;

  const done = async (message: string) => {
    toast.success(message);
    await refresh();
    onOpenChange(false);
  };

  const approve = async (who: 'manager' | 'finance') => {
    setBusy(who);
    setFormError(null);
    try {
      if (who === 'manager') await svc.managerApprove(c.id);
      else await svc.financeApprove(c.id);
      await done(who === 'manager' ? ExpenseMessages.ClaimApproved : ExpenseMessages.ClaimApprovedForPayment);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const onReject = async (v: RejectReasonForm) => {
    setFormError(null);
    try {
      await svc.reject(c.id, v.reason);
      await done(ExpenseMessages.ClaimRejected);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  const footer = !canAct ? <Button variant="secondary" onClick={() => onOpenChange(false)}>Close</Button>
    : mode === 'reject' ? <>
      <Button variant="secondary" onClick={() => setMode('view')}>Back</Button>
      <Button type="submit" form="reject-claim" variant="danger" loading={isSubmitting}>Reject claim</Button>
    </> : <>
      {c.canReject && <Button variant="secondary" onClick={() => setMode('reject')}>Reject</Button>}
      {c.canManagerApprove && <Button variant={c.canFinanceApprove ? 'secondary' : 'primary'} onClick={() => approve('manager')} loading={busy === 'manager'}>Approve</Button>}
      {c.canFinanceApprove && <Button onClick={() => approve('finance')} loading={busy === 'finance'}>Approve for payment</Button>}
    </>;

  return (
    <Modal open onOpenChange={onOpenChange} title={`${c.employeeName} · Claim #${c.id}`}
      description={<span className="flex items-center gap-2">{c.employeeCode} <ExpenseStatusBadge status={c.status} /></span>}
      footer={footer}>
      <div className="space-y-4">
        {formError && <Alert tone="danger" title={formError} />}
        <ExpenseDetails claim={c} />
        {mode === 'reject' && (
          <form id="reject-claim" onSubmit={handleSubmit(onReject)} noValidate>
            <Field label="Reason for the employee" htmlFor="er-reason" error={errors.reason?.message}>
              <Textarea id="er-reason" rows={2} aria-invalid={!!errors.reason} {...register('reason')} />
            </Field>
          </form>
        )}
      </div>
    </Modal>
  );
}
