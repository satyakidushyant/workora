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
import { localToday } from '@/lib/dates';
import { RECEIPT_ACCEPT, receiptProblem } from '../format';
import { useRefreshExpenses } from '../hooks/useExpenses';
import { expenseDateProblem, submitExpenseSchema, type SubmitExpenseForm } from '../schemas/expense.schema';
import { expensesService as svc } from '../services/expenses.service';
import { ExpenseCategory, type ExpenseCategoryCode } from '../types';
import { ExpenseMessages } from '@/features/expenses/messages';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
const fields = ['category', 'expenseDate', 'amount', 'merchantName', 'description'] as const;

/** The signed-in employee claims an expense, with its receipt. */
export function SubmitExpenseModal({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshExpenses();
  const [formError, setFormError] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<File | null>(null);
  const [receiptError, setReceiptError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } =
    useForm<SubmitExpenseForm>({ resolver: zodResolver(submitExpenseSchema) });
  const today = localToday();

  useEffect(() => {
    if (open) {
      reset({ category: 1, expenseDate: today, merchantName: '', description: '' });
      setReceipt(null);
      setReceiptError(null);
      setFormError(null);
    }
  }, [open, reset, today]);

  const onSubmit = async (v: SubmitExpenseForm) => {
    setFormError(null);
    const dateProblem = expenseDateProblem(v.expenseDate, today);
    if (dateProblem) { setError('expenseDate', { message: dateProblem }); return; }
    // FR-26.1: every claim carries its receipt.
    const fileProblem = receipt ? receiptProblem(receipt) : ExpenseMessages.AttachReceipt;
    if (fileProblem) { setReceiptError(fileProblem); return; }
    try {
      await svc.submit({ ...v, category: v.category as ExpenseCategoryCode, merchantName: v.merchantName || undefined, receipt });
      toast.success(ExpenseMessages.ClaimSubmitted);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Claim an expense"
      description="Your manager or finance approves it, and it is paid with your next salary."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="submit-expense" loading={isSubmitting}>Submit claim</Button>
      </>}>
      <form id="submit-expense" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Category" htmlFor="se-cat" error={errors.category?.message}>
            <Select id="se-cat" {...register('category', { valueAsNumber: true })}>
              {Object.entries(ExpenseCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Date" htmlFor="se-date" error={errors.expenseDate?.message}>
            <Input id="se-date" type="date" max={today} aria-invalid={!!errors.expenseDate} {...register('expenseDate')} />
          </Field>
          <Field label="Amount" htmlFor="se-amount" error={errors.amount?.message}>
            <Input id="se-amount" type="number" inputMode="decimal" min={0.01} step="0.01" aria-invalid={!!errors.amount} {...register('amount', num)} />
          </Field>
          <Field label="Merchant" htmlFor="se-merchant" error={errors.merchantName?.message} hint="Optional">
            <Input id="se-merchant" {...register('merchantName')} />
          </Field>
        </div>
        <Field label="What was it for?" htmlFor="se-desc" error={errors.description?.message}>
          <Textarea id="se-desc" rows={2} aria-invalid={!!errors.description} {...register('description')} />
        </Field>
        <Field label="Receipt" htmlFor="se-receipt" error={receiptError ?? undefined} hint="Required. PDF or image, up to 5 MB.">
          <Input id="se-receipt" type="file" accept={RECEIPT_ACCEPT} aria-invalid={!!receiptError}
            onChange={(e) => { const f = e.target.files?.[0] ?? null; setReceipt(f); setReceiptError(receiptProblem(f)); }} />
        </Field>
      </form>
    </Modal>
  );
}
