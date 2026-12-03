'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { localToday, shiftDate } from '@/lib/dates';
import { useRefreshPerformance } from '../hooks/usePerformance';
import { goalSchema, progressSchema, type GoalForm, type ProgressForm } from '../schemas/performance.schema';
import { performanceService as svc } from '../services/performance.service';
import type { Goal } from '../types';
import { PerformanceMessages } from '@/features/performance/messages';

/** Set a goal or change one. With `chooseEmployee`, a manager or HR picks whose goal it is. */
export function GoalFormModal({ open, onOpenChange, editing, chooseEmployee }: {
  open: boolean; onOpenChange: (v: boolean) => void; editing?: Goal; chooseEmployee?: boolean;
}) {
  const refresh = useRefreshPerformance();
  const pick = chooseEmployee && !editing;
  const [formError, setFormError] = useState<string | null>(null);
  const { control, register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<GoalForm>({ resolver: zodResolver(goalSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? { title: editing.title, description: editing.description ?? '', targetDate: editing.targetDate }
      : { title: '', description: '', targetDate: shiftDate(localToday(), 90), employeeId: undefined });
  }, [open, editing, reset]);

  const onSubmit = async (v: GoalForm) => {
    setFormError(null);
    if (pick && !v.employeeId) { setError('employeeId', { message: PerformanceMessages.ChooseWhoseGoalItIs }); return; }
    try {
      if (editing) await svc.updateGoal(editing.id, v);
      else await svc.createGoal({ ...v, employeeId: pick ? v.employeeId : null });
      toast.success(editing ? PerformanceMessages.GoalSaved : PerformanceMessages.GoalSet);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['title', 'description', 'targetDate', 'employeeId']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={editing ? 'Edit goal' : 'New goal'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="goal-form" loading={isSubmitting}>{editing ? 'Save' : 'Set goal'}</Button>
      </>}>
      <form id="goal-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        {pick && (
          <Field label="For" htmlFor="gf-emp" error={errors.employeeId?.message} hint="Managers can choose the people who report to them.">
            <Controller control={control} name="employeeId" render={({ field }) => (
              <EmployeePicker id="gf-emp" value={field.value ?? null} onChange={(v) => field.onChange(v ?? undefined)} invalid={!!errors.employeeId} />
            )} />
          </Field>
        )}
        <Field label="Goal" htmlFor="gf-title" error={errors.title?.message}>
          <Input id="gf-title" autoFocus aria-invalid={!!errors.title} {...register('title')} />
        </Field>
        <Field label="Details" htmlFor="gf-desc" error={errors.description?.message} hint="How you will know it is done.">
          <Textarea id="gf-desc" rows={3} aria-invalid={!!errors.description} {...register('description')} />
        </Field>
        <Field label="By" htmlFor="gf-date" error={errors.targetDate?.message}>
          <Input id="gf-date" type="date" className="sm:w-48" min={editing ? undefined : localToday()} aria-invalid={!!errors.targetDate} {...register('targetDate')} />
        </Field>
      </form>
    </Modal>
  );
}

/** Record progress on a goal. */
export function GoalProgressModal({ goal, open, onOpenChange }: { goal: Goal; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshPerformance();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, setValue, formState: { errors, isSubmitting } } = useForm<ProgressForm>({ resolver: zodResolver(progressSchema) });
  const value = watch('progress');

  useEffect(() => { if (open) { reset({ progress: goal.progress, note: '' }); setFormError(null); } }, [open, goal.progress, reset]);

  const onSubmit = async (v: ProgressForm) => {
    setFormError(null);
    try {
      await svc.progress(goal.id, v);
      toast.success(v.progress === 100 ? PerformanceMessages.GoalCompleted : PerformanceMessages.ProgressSaved);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['progress', 'note']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Update progress" description={goal.title}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="goal-progress" loading={isSubmitting}>Save</Button>
      </>}>
      <form id="goal-progress" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Progress (%)" htmlFor="gp-value" error={errors.progress?.message} hint="100% marks the goal complete.">
          <div className="flex items-center gap-3">
            <input type="range" min={0} max={100} step={5} aria-label="Progress slider" className="flex-1 accent-brand-600"
              value={Number.isFinite(value) ? value : 0} onChange={(e) => setValue('progress', Number(e.target.value))} />
            <Input id="gp-value" type="number" min={0} max={100} className="w-24" aria-invalid={!!errors.progress} {...register('progress', { valueAsNumber: true })} />
          </div>
        </Field>
        <Field label="Note" htmlFor="gp-note" error={errors.note?.message}>
          <Textarea id="gp-note" rows={2} placeholder="What moved since last time" aria-invalid={!!errors.note} {...register('note')} />
        </Field>
      </form>
    </Modal>
  );
}
