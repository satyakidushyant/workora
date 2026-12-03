'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { roleErrorMessage } from '../messages';
import { roleSchema, type RoleForm } from '../schemas/role.schema';

/** Name + description form, used to create, rename and clone roles. */
export function RoleFormModal({ open, onOpenChange, title, description, submitLabel, initial, onSubmit }: {
  open: boolean; onOpenChange: (v: boolean) => void; title: string; description?: string; submitLabel: string;
  initial?: RoleForm; onSubmit: (v: RoleForm) => Promise<void>;
}) {
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<RoleForm>({ resolver: zodResolver(roleSchema), defaultValues: initial });
  useEffect(() => { if (open) { reset(initial); setFormError(null); } }, [open, initial, reset]);

  const submit = async (v: RoleForm) => {
    setFormError(null);
    try {
      await onSubmit({ name: v.name, description: v.description || undefined });
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['name', 'description']);
      setFormError(unmatched ? roleErrorMessage(e) : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={title}
      description={description}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="role-form" loading={isSubmitting}>{submitLabel}</Button></>}
    >
      <form id="role-form" onSubmit={handleSubmit(submit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label="Name" htmlFor="r-name" error={errors.name?.message}><Input id="r-name" aria-invalid={!!errors.name} {...register('name')} /></Field>
        <Field label="Description" htmlFor="r-desc" error={errors.description?.message}><Textarea id="r-desc" {...register('description')} /></Field>
      </form>
    </Modal>
  );
}
