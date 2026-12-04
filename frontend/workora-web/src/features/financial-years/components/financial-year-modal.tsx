'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshFinancialYears } from '../hooks/useFinancialYears';
import { FinancialYearMessages as Msg } from '../messages';
import { financialYearSchema, type FinancialYearForm } from '../schemas/financial-year.schema';
import { financialYearsService as svc } from '../services/financial-years.service';
import type { FinancialYear, SuggestedFinancialYear } from '../types';

export type FinancialYearTarget = { year: FinancialYear } | { suggested: SuggestedFinancialYear };

/** Add a financial year, or change an open one. */
export function FinancialYearModal({ target, onOpenChange }: { target: FinancialYearTarget | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshFinancialYears();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<FinancialYearForm>({ resolver: zodResolver(financialYearSchema) });
  useEffect(() => {
    if (!target) return;
    setFormError(null);
    const y = 'year' in target ? target.year : target.suggested;
    reset({ name: 'year' in target ? y.name : '', startDate: y.startDate, endDate: y.endDate, makeCurrent: false });
  }, [target, reset]);
  if (!target) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const editing = 'year' in target ? target.year : null;

  const onSubmit = async (v: FinancialYearForm) => {
    setFormError(null);
    const body = { name: v.name || null, startDate: v.startDate, endDate: v.endDate, makeCurrent: v.makeCurrent };
    try {
      if (editing) await svc.update(editing.id, body);
      else await svc.create(body);
      toast.success(editing ? Msg.Saved : Msg.Added);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['name', 'startDate', 'endDate']);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={editing ? Msg.EditTitle : Msg.AddTitle}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button type="submit" form="fy-form" loading={isSubmitting}>{Msg.Save}</Button></>}
    >
      <form id="fy-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label={Msg.StartDate} htmlFor="fy-start" error={errors.startDate?.message}>
            <Input id="fy-start" type="date" aria-invalid={!!errors.startDate} {...register('startDate')} />
          </Field>
          <Field label={Msg.EndDate} htmlFor="fy-end" error={errors.endDate?.message}>
            <Input id="fy-end" type="date" aria-invalid={!!errors.endDate} {...register('endDate')} />
          </Field>
        </div>
        <Field label={Msg.Name} htmlFor="fy-name" error={errors.name?.message} hint={Msg.NameHint}>
          <Input id="fy-name" maxLength={50} aria-invalid={!!errors.name} {...register('name')} />
        </Field>
        {!editing && (
          <label className="flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300">
            <input type="checkbox" className="h-4 w-4 rounded border-slate-300" {...register('makeCurrent')} />
            {Msg.MakeCurrentLabel}
          </label>
        )}
      </form>
    </Modal>
  );
}
