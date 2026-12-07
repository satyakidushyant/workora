'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { formatHours } from '@/features/attendance/format';
import { localToday } from '@/lib/dates';
import { hoursBetween } from '../format';
import { useRefreshOvertime } from '../hooks/useOvertime';
import { overtimeDateProblem, overtimeSchema, type OvertimeForm } from '../schemas/overtime.schema';
import { overtimeService as svc } from '../services/overtime.service';
import { OvertimeMessages } from '@/features/overtime/messages';

const fields = ['overtimeDate', 'startTime', 'endTime', 'reason'] as const;

/** The signed-in employee asks for overtime they worked or plan to work. */
export function RequestOvertimeModal({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshOvertime();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, watch, setError, formState: { errors, isSubmitting } } =
    useForm<OvertimeForm>({ resolver: zodResolver(overtimeSchema) });
  const today = localToday();

  useEffect(() => {
    if (open) { reset({ overtimeDate: today, startTime: '18:00', endTime: '20:00', reason: '' }); setFormError(null); }
  }, [open, reset, today]);

  const start = watch('startTime');
  const end = watch('endTime');
  const hours = start && end ? hoursBetween(start, end) : null;
  const nextDay = !!start && !!end && end <= start;

  const onSubmit = async (v: OvertimeForm) => {
    setFormError(null);
    const dateProblem = overtimeDateProblem(v.overtimeDate, today);
    if (dateProblem) { setError('overtimeDate', { message: dateProblem }); return; }
    try {
      await svc.request(v);
      toast.success(OvertimeMessages.OvertimeRequestSent);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Request overtime"
      description="Your manager or HR approves it, and it is paid with your salary at the company's overtime rates."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="request-ot" loading={isSubmitting}>Send request</Button>
      </>}>
      <form id="request-ot" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Date" htmlFor="ot-date" error={errors.overtimeDate?.message}>
          <Input id="ot-date" type="date" className="sm:w-48" aria-invalid={!!errors.overtimeDate} {...register('overtimeDate')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="From" htmlFor="ot-start" error={errors.startTime?.message}>
            <Input id="ot-start" type="time" aria-invalid={!!errors.startTime} {...register('startTime')} />
          </Field>
          <Field label="To" htmlFor="ot-end" error={errors.endTime?.message} hint={nextDay ? 'Ends the next day' : undefined}>
            <Input id="ot-end" type="time" aria-invalid={!!errors.endTime} {...register('endTime')} />
          </Field>
        </div>
        {hours !== null && <p className="text-sm text-slate-600 dark:text-slate-400">{formatHours(hours)} of overtime.</p>}
        <Field label="What is it for?" htmlFor="ot-reason" error={errors.reason?.message}>
          <Textarea id="ot-reason" rows={2} aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}
