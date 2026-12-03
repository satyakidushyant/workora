'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRoles } from '@/features/roles/hooks/useRoles';
import { userErrorMessage } from '../messages';
import { createUserSchema, type CreateUserForm } from '../schemas/user.schema';
import { usersService } from '../services/users.service';
import { UserMessages } from '@/features/users/messages';

const fields = ['firstName', 'lastName', 'email', 'password', 'roleId'] as const;

export function CreateUserModal({ open, onOpenChange, onCreated }: { open: boolean; onOpenChange: (v: boolean) => void; onCreated: () => void }) {
  const router = useRouter();
  const { data: roles } = useRoles();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, setError, reset, formState: { errors, isSubmitting } } = useForm<CreateUserForm>({ resolver: zodResolver(createUserSchema) });

  const onSubmit = async (v: CreateUserForm) => {
    setFormError(null);
    try {
      const user = await usersService.create(v);
      toast.success(UserMessages.UserCreated, UserMessages.ShareTemporaryPasswordWithThem);
      reset();
      onCreated();
      onOpenChange(false);
      router.push(`/app/users/${user.id}`);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, fields);
      setFormError(unmatched ? userErrorMessage(e) : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Add user"
      description="The user signs in with this email and the temporary password you set."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="user-form" loading={isSubmitting}>Add user</Button></>}
    >
      <form id="user-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{formError}</p>}
        <Field label="First name" htmlFor="u-first" error={errors.firstName?.message}><Input id="u-first" aria-invalid={!!errors.firstName} {...register('firstName')} /></Field>
        <Field label="Last name" htmlFor="u-last" error={errors.lastName?.message}><Input id="u-last" aria-invalid={!!errors.lastName} {...register('lastName')} /></Field>
        <Field label="Email" htmlFor="u-email" error={errors.email?.message} className="sm:col-span-2"><Input id="u-email" type="email" autoComplete="off" aria-invalid={!!errors.email} {...register('email')} /></Field>
        <Field label="Temporary password" htmlFor="u-pass" error={errors.password?.message} className="sm:col-span-2"><Input id="u-pass" type="password" autoComplete="new-password" aria-invalid={!!errors.password} {...register('password')} /></Field>
        <Field label="Role" htmlFor="u-role" error={errors.roleId?.message} className="sm:col-span-2" hint="You can add more roles after creating the user.">
          <Select id="u-role" defaultValue="" aria-invalid={!!errors.roleId} {...register('roleId', { setValueAs: (v: string) => (v === '' ? undefined : Number(v)) })}>
            <option value="">Choose a role</option>
            {roles?.map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}
          </Select>
        </Field>
      </form>
    </Modal>
  );
}
