'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import type { EmployeeDetail } from '@/features/employees/types';
import { useRefreshMine } from '../hooks/useMy';
import { passwordSchema, profileSchema, type PasswordForm, type ProfileForm } from '../schemas/my.schema';
import { myService } from '../services/my.service';
import { SelfServiceMessages } from '@/features/my/messages';

/** Phone and address are the details an employee may change themselves. */
export function ContactModal({ open, onOpenChange, profile }: { open: boolean; onOpenChange: (v: boolean) => void; profile: EmployeeDetail | undefined }) {
  const refresh = useRefreshMine();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<ProfileForm>({ resolver: zodResolver(profileSchema) });
  useEffect(() => { if (open) { setFormError(null); reset({ phone: profile?.phone ?? '', address: profile?.address ?? '' }); } }, [open, profile, reset]);

  const onSubmit = async (v: ProfileForm) => {
    setFormError(null);
    try {
      await myService.updateProfile(v.phone || null, v.address || null);
      toast.success(SelfServiceMessages.ContactDetailsSaved);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['phone', 'address']);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Edit contact details"
      description="Ask HR to change anything else, such as your name or bank account."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="contact-form" loading={isSubmitting}>Save</Button></>}
    >
      <form id="contact-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label="Phone" htmlFor="p-phone" error={errors.phone?.message}><Input id="p-phone" type="tel" autoComplete="tel" aria-invalid={!!errors.phone} {...register('phone')} /></Field>
        <Field label="Address" htmlFor="p-address" error={errors.address?.message}><Textarea id="p-address" rows={3} autoComplete="street-address" {...register('address')} /></Field>
      </form>
    </Modal>
  );
}

export function PasswordModal({ open, onOpenChange }: { open: boolean; onOpenChange: (v: boolean) => void }) {
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<PasswordForm>({ resolver: zodResolver(passwordSchema) });
  useEffect(() => { if (open) { setFormError(null); reset({ oldPassword: '', newPassword: '', confirm: '' }); } }, [open, reset]);

  const onSubmit = async (v: PasswordForm) => {
    setFormError(null);
    try {
      await myService.changePassword(v.oldPassword, v.newPassword);
      toast.success(SelfServiceMessages.PasswordChanged, SelfServiceMessages.UseNewPasswordNextTime);
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['oldPassword', 'newPassword']);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Change password"
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="password-form" loading={isSubmitting}>Change password</Button></>}
    >
      <form id="password-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label="Current password" htmlFor="pw-old" error={errors.oldPassword?.message}>
          <Input id="pw-old" type="password" autoComplete="current-password" aria-invalid={!!errors.oldPassword} {...register('oldPassword')} />
        </Field>
        <Field label="New password" htmlFor="pw-new" error={errors.newPassword?.message} hint="At least 8 characters with an uppercase letter, a lowercase letter, a digit and a symbol.">
          <Input id="pw-new" type="password" autoComplete="new-password" aria-invalid={!!errors.newPassword} {...register('newPassword')} />
        </Field>
        <Field label="Repeat new password" htmlFor="pw-confirm" error={errors.confirm?.message}>
          <Input id="pw-confirm" type="password" autoComplete="new-password" aria-invalid={!!errors.confirm} {...register('confirm')} />
        </Field>
      </form>
    </Modal>
  );
}
