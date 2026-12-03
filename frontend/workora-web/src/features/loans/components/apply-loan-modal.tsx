'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { formatMoney } from '@/features/payroll/format';
import { estimateInstalments } from '../format';
import { useRefreshLoans } from '../hooks/useLoans';
import { applyLoanSchema, type ApplyLoanForm } from '../schemas/loan.schema';
import { loansService as svc } from '../services/loans.service';
import { LoanType, type LoanTypeCode } from '../types';
import { LoanMessages } from '@/features/loans/messages';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
const fields = ['loanType', 'principalAmount', 'tenureMonths', 'reason'] as const;

/** The signed-in employee asks for a loan or salary advance. */
export function ApplyLoanModal({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshLoans();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, watch, setError, formState: { errors, isSubmitting } } =
    useForm<ApplyLoanForm>({ resolver: zodResolver(applyLoanSchema) });

  useEffect(() => {
    if (open) { reset({ loanType: 1, reason: '' }); setFormError(null); }
  }, [open, reset]);

  const estimate = estimateInstalments(Number(watch('principalAmount')), Number(watch('tenureMonths')));

  const onSubmit = async (v: ApplyLoanForm) => {
    setFormError(null);
    try {
      await svc.apply({ ...v, loanType: v.loanType as LoanTypeCode });
      toast.success(LoanMessages.LoanRequestSent);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Ask for a loan"
      description="Finance reviews your request. Once approved, instalments are deducted from your salary each month."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="apply-loan" loading={isSubmitting}>Send request</Button>
      </>}>
      <form id="apply-loan" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Type" htmlFor="al-type">
          <Select id="al-type" {...register('loanType', { valueAsNumber: true })}>
            {Object.entries(LoanType).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
          </Select>
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Amount" htmlFor="al-amount" error={errors.principalAmount?.message}>
            <Input id="al-amount" type="number" inputMode="decimal" min={1} step="0.01" aria-invalid={!!errors.principalAmount} {...register('principalAmount', num)} />
          </Field>
          <Field label="Repay over (months)" htmlFor="al-months" error={errors.tenureMonths?.message}>
            <Input id="al-months" type="number" inputMode="numeric" min={1} max={60} aria-invalid={!!errors.tenureMonths} {...register('tenureMonths', num)} />
          </Field>
        </div>
        {estimate && (
          <p className="text-sm text-slate-600 dark:text-slate-400">
            About <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{formatMoney(estimate.emi)}</span> a month
            {estimate.last !== estimate.emi && <> (last instalment {formatMoney(estimate.last)})</>}.
          </p>
        )}
        <Field label="What is it for?" htmlFor="al-reason" error={errors.reason?.message}>
          <Textarea id="al-reason" rows={3} aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}
