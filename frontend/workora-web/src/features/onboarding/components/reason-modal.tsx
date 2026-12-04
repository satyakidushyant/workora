'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { reasonSchema, type ReasonForm } from '../schemas/onboarding.schema';

/** Asks for a reason (send back, not needed, cancel) and hands it to `onSubmit`. */
export function ReasonModal({ open, onOpenChange, title, description, label, confirmLabel, danger, onSubmit }: {
  open: boolean;
  onOpenChange: (v: boolean) => void;
  title: string;
  description: string;
  label: string;
  confirmLabel: string;
  danger?: boolean;
  onSubmit: (reason: string) => Promise<void>;
}) {
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<ReasonForm>({ resolver: zodResolver(reasonSchema) });

  useEffect(() => { if (open) { reset({ reason: '' }); setFormError(null); } }, [open, reset]);

  const submit = async (v: ReasonForm) => {
    setFormError(null);
    try {
      await onSubmit(v.reason);
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['reason']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={title} description={description}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Back</Button>
        <Button type="submit" form="onb-reason" variant={danger ? 'danger' : 'primary'} loading={isSubmitting}>{confirmLabel}</Button>
      </>}>
      <form id="onb-reason" className="space-y-4" onSubmit={handleSubmit(submit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label={label} htmlFor="onb-reason-text" error={errors.reason?.message}>
          <Textarea id="onb-reason-text" rows={3} aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}
