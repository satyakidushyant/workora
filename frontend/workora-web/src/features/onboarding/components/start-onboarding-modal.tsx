'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { OnboardingMessages } from '@/features/onboarding/messages';
import { useRefreshOnboarding } from '../hooks/useOnboarding';
import { startSchema, type StartForm } from '../schemas/onboarding.schema';
import { onboardingService as svc } from '../services/onboarding.service';

/** The API's error code when the company's checklist has no items yet. */
const CHECKLIST_EMPTY = 'ONBOARDING_CHECKLIST_EMPTY';

/**
 * Starts onboarding for a new joiner from the company checklist.
 * With `employeeId` the joiner is fixed (from their profile); without it HR picks one.
 */
export function StartOnboardingModal({ employeeId, employeeName, open, onOpenChange }: {
  employeeId?: number; employeeName?: string; open: boolean; onOpenChange: (v: boolean) => void;
}) {
  const router = useRouter();
  const refresh = useRefreshOnboarding();
  const [formError, setFormError] = useState<string | null>(null);
  const [checklistEmpty, setChecklistEmpty] = useState(false);
  const { control, register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } =
    useForm<StartForm>({ resolver: zodResolver(startSchema) });

  useEffect(() => {
    if (open) { reset({ employeeId: employeeId ?? (undefined as unknown as number), startDate: '' }); setFormError(null); setChecklistEmpty(false); }
  }, [open, employeeId, reset]);

  const onSubmit = async (v: StartForm) => {
    setFormError(null);
    setChecklistEmpty(false);
    try {
      const detail = await svc.start(v.employeeId, v.startDate);
      toast.success(OnboardingMessages.Started(detail.onboarding.employeeName));
      await refresh();
      onOpenChange(false);
      router.push(`/app/onboarding/${detail.onboarding.id}`);
    } catch (e) {
      setChecklistEmpty(ApiError.from(e).errorCode === CHECKLIST_EMPTY);
      setFormError(applyServerErrors(e, setError, ['employeeId', 'startDate']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={employeeName ? `Start onboarding for ${employeeName}` : 'Start onboarding'}
      description="The new joiner gets every item of the company checklist, with due dates counted from the joining date."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="start-onboarding" loading={isSubmitting}>Start</Button>
      </>}>
      <form id="start-onboarding" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && (
          <Alert tone="danger" title={formError}
            action={checklistEmpty ? <Button size="sm" variant="secondary" asChild><Link href="/app/onboarding/checklist">Set up the checklist</Link></Button> : undefined} />
        )}
        {employeeId === undefined && (
          <Field label="New joiner" htmlFor="so-emp" error={errors.employeeId?.message}>
            <Controller control={control} name="employeeId" render={({ field }) => (
              <EmployeePicker id="so-emp" value={field.value ?? null} onChange={(v) => field.onChange(v ?? undefined)} invalid={!!errors.employeeId} />
            )} />
          </Field>
        )}
        <Field label="Joining date" htmlFor="so-date" error={errors.startDate?.message} hint="Leave empty to use the hire date on the employee's record.">
          <Input id="so-date" type="date" {...register('startDate')} />
        </Field>
      </form>
    </Modal>
  );
}
