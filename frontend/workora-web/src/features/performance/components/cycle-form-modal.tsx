'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshPerformance } from '../hooks/usePerformance';
import { cycleSchema, type CycleForm } from '../schemas/performance.schema';
import { performanceService as svc } from '../services/performance.service';
import type { Cycle, CycleDetail } from '../types';
import { PerformanceMessages } from '@/features/performance/messages';

const fields = ['name', 'periodStart', 'periodEnd', 'dueDate'] as const;

function defaults(): CycleForm {
  const y = new Date().getFullYear();
  const h2 = new Date().getMonth() >= 6;
  return h2
    ? { name: `H2 ${y}`, periodStart: `${y}-07-01`, periodEnd: `${y}-12-31`, dueDate: `${y + 1}-01-31` }
    : { name: `H1 ${y}`, periodStart: `${y}-01-01`, periodEnd: `${y}-06-30`, dueDate: `${y}-07-31` };
}

/** New review cycle, or change one. */
export function CycleFormModal({ open, onOpenChange, editing, onSaved }: {
  open: boolean; onOpenChange: (v: boolean) => void; editing?: Cycle; onSaved?: (d: CycleDetail) => void;
}) {
  const refresh = useRefreshPerformance();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<CycleForm>({ resolver: zodResolver(cycleSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing ? { name: editing.name, periodStart: editing.periodStart, periodEnd: editing.periodEnd, dueDate: editing.dueDate } : defaults());
  }, [open, editing, reset]);

  const onSubmit = async (v: CycleForm) => {
    setFormError(null);
    try {
      const d = editing ? await svc.updateCycle(editing.id, v) : await svc.createCycle(v);
      toast.success(editing ? PerformanceMessages.CycleSaved : PerformanceMessages.CycleOpened);
      await refresh();
      onOpenChange(false);
      onSaved?.(d);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={editing ? 'Edit cycle' : 'New review cycle'}
      description={editing ? undefined : 'Add the people to review once it is open.'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="cycle-form" loading={isSubmitting}>{editing ? 'Save' : 'Open cycle'}</Button>
      </>}>
      <form id="cycle-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Name" htmlFor="cy-name" error={errors.name?.message}>
          <Input id="cy-name" autoFocus aria-invalid={!!errors.name} {...register('name')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Period from" htmlFor="cy-start" error={errors.periodStart?.message}>
            <Input id="cy-start" type="date" aria-invalid={!!errors.periodStart} {...register('periodStart')} />
          </Field>
          <Field label="Period to" htmlFor="cy-end" error={errors.periodEnd?.message}>
            <Input id="cy-end" type="date" aria-invalid={!!errors.periodEnd} {...register('periodEnd')} />
          </Field>
        </div>
        <Field label="Reviews due" htmlFor="cy-due" error={errors.dueDate?.message}>
          <Input id="cy-due" type="date" className="sm:w-48" aria-invalid={!!errors.dueDate} {...register('dueDate')} />
        </Field>
      </form>
    </Modal>
  );
}
