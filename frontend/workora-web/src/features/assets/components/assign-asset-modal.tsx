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
import { localToday } from '@/lib/dates';
import { useRefreshAssets } from '../hooks/useAssets';
import { assignSchema, type AssignForm } from '../schemas/asset.schema';
import { assetsService as svc } from '../services/assets.service';
import type { Asset } from '../types';
import { AssetMessages } from '@/features/assets/messages';

const fields = ['employeeId', 'assignedDate', 'notes'] as const;

/** Hand an available asset to an employee. */
export function AssignAssetModal({ asset, open, onOpenChange }: { asset: Asset; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshAssets();
  const [formError, setFormError] = useState<string | null>(null);
  const { control, register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<AssignForm>({ resolver: zodResolver(assignSchema) });

  useEffect(() => {
    if (open) { reset({ employeeId: undefined, assignedDate: localToday(), notes: '' }); setFormError(null); }
  }, [open, reset]);

  const onSubmit = async (v: AssignForm) => {
    setFormError(null);
    try {
      await svc.assign(asset.id, v);
      toast.success(AssetMessages.AssetAssigned);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`Assign ${asset.assetTag}`} description={asset.name}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="assign-asset" loading={isSubmitting}>Assign</Button>
      </>}>
      <form id="assign-asset" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Employee" htmlFor="aa-emp" error={errors.employeeId?.message}>
          <Controller control={control} name="employeeId" render={({ field }) => (
            <EmployeePicker id="aa-emp" value={field.value ?? null} onChange={(v) => field.onChange(v ?? undefined)} invalid={!!errors.employeeId} />
          )} />
        </Field>
        <Field label="Handed over on" htmlFor="aa-date" error={errors.assignedDate?.message}>
          <Input id="aa-date" type="date" className="sm:w-48" max={localToday()} aria-invalid={!!errors.assignedDate} {...register('assignedDate')} />
        </Field>
        <Field label="Note" htmlFor="aa-notes" error={errors.notes?.message} hint="Accessories, condition, anything to remember.">
          <Textarea id="aa-notes" rows={2} aria-invalid={!!errors.notes} {...register('notes')} />
        </Field>
      </form>
    </Modal>
  );
}
