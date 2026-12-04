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
import { localToday } from '@/lib/dates';
import { addDays } from '../format';
import { useRefreshExits } from '../hooks/useExits';
import { ExitMessages as Msg } from '../messages';
import { resignSchema, type ResignForm } from '../schemas/exit.schema';
import { exitsService as svc } from '../services/exits.service';

const fields = ['lastWorkingDay', 'reason'] as const;

/** The employee resigns, asking for a last working day (30 days ahead by default). */
export function ResignModal({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshExits();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } =
    useForm<ResignForm>({ resolver: zodResolver(resignSchema) });
  const today = localToday();

  useEffect(() => {
    if (open) {
      reset({ lastWorkingDay: addDays(today, 30), reason: '' });
      setFormError(null);
    }
  }, [open, reset, today]);

  const onSubmit = async (v: ResignForm) => {
    setFormError(null);
    try {
      await svc.resign(v.lastWorkingDay, v.reason);
      toast.success(Msg.Resigned);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.ResignTitle} description={Msg.ResignDescription}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button type="submit" form="resign" loading={isSubmitting}>{Msg.Resign}</Button>
      </>}>
      <form id="resign" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label={Msg.LastDay} htmlFor="rs-lastday" error={errors.lastWorkingDay?.message}>
          <Input id="rs-lastday" type="date" min={today} max={addDays(today, 180)} aria-invalid={!!errors.lastWorkingDay} {...register('lastWorkingDay')} />
        </Field>
        <Field label={Msg.Reason} htmlFor="rs-reason" error={errors.reason?.message}>
          <Textarea id="rs-reason" rows={3} aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}
