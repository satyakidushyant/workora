'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useRouter } from 'next/navigation';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { employeesService } from '@/features/employees/services/employees.service';
import { useRoles } from '@/features/roles/hooks/useRoles';
import { useSessionStore } from '@workora/shared/store/session.store';
import { canChangeOwnerRole, OwnerRole } from '../owner-role';
import { userErrorMessage } from '../messages';
import { createUserSchema, type CreateUserForm } from '../schemas/user.schema';
import { usersService } from '../services/users.service';
import { UserMessages } from '@/features/users/messages';

const fields = ['firstName', 'lastName', 'email', 'password', 'roleId', 'employeeId'] as const;

/** The employee a login is created for, when it is opened from their profile. */
export interface LoginFor { id: number; firstName: string; lastName: string; email: string; fullName: string }

/**
 * Adds a user. Choosing an employee fills in their name and email and links the login to their record,
 * so their My pages work. With `employee` (from the employee's profile) the employee is fixed.
 */
export function CreateUserModal({ open, onOpenChange, onCreated, employee }: {
  open: boolean; onOpenChange: (v: boolean) => void; onCreated?: () => void; employee?: LoginFor;
}) {
  const router = useRouter();
  const { data: allRoles } = useRoles();
  const mayChangeOwner = canChangeOwnerRole(useSessionStore((s) => s.me?.roles));
  // Only the owner can make someone an owner.
  const roles = allRoles?.filter((r) => mayChangeOwner || r.name !== OwnerRole);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, setError, reset, setValue, formState: { errors, isSubmitting } } =
    useForm<CreateUserForm>({ resolver: zodResolver(createUserSchema) });
  const employeeRoleId = roles?.find((r) => r.name === 'Employee')?.id;

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(employee
      ? { firstName: employee.firstName, lastName: employee.lastName, email: employee.email, password: '', employeeId: employee.id, roleId: employeeRoleId as number }
      : { firstName: '', lastName: '', email: '', password: '', employeeId: undefined, roleId: undefined as unknown as number });
  }, [open, employee, employeeRoleId, reset]);

  /** Fills the name and email from the chosen employee, and suggests the Employee role. */
  const pickEmployee = async (id: number | null) => {
    setValue('employeeId', id ?? undefined);
    if (id == null) return;
    const e = await employeesService.get(id).catch(() => null);
    if (!e) return;
    setValue('firstName', e.firstName, { shouldValidate: true });
    setValue('lastName', e.lastName, { shouldValidate: true });
    setValue('email', e.email, { shouldValidate: true });
    if (employeeRoleId) setValue('roleId', employeeRoleId, { shouldValidate: true });
  };

  const onSubmit = async (v: CreateUserForm) => {
    setFormError(null);
    try {
      const user = await usersService.create(v);
      toast.success(employee ? UserMessages.LoginCreated(employee.fullName) : UserMessages.UserCreated, UserMessages.ShareTemporaryPasswordWithThem);
      onCreated?.();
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
      title={employee ? `Create login for ${employee.fullName}` : 'Add user'}
      description="The user signs in with this email and the temporary password you set."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="user-form" loading={isSubmitting}>{employee ? 'Create login' : 'Add user'}</Button></>}
    >
      <form id="user-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{formError}</p>}
        {!employee && (
          <Field label="Employee" htmlFor="u-emp" error={errors.employeeId?.message} className="sm:col-span-2" hint={UserMessages.EmployeeLinkHint}>
            <Controller control={control} name="employeeId" render={({ field }) => (
              <EmployeePicker id="u-emp" withoutLogin value={field.value ?? null} onChange={(id) => void pickEmployee(id)} invalid={!!errors.employeeId} />
            )} />
          </Field>
        )}
        <Field label="First name" htmlFor="u-first" error={errors.firstName?.message}><Input id="u-first" aria-invalid={!!errors.firstName} {...register('firstName')} /></Field>
        <Field label="Last name" htmlFor="u-last" error={errors.lastName?.message}><Input id="u-last" aria-invalid={!!errors.lastName} {...register('lastName')} /></Field>
        <Field label="Email" htmlFor="u-email" error={errors.email?.message} className="sm:col-span-2"><Input id="u-email" type="email" autoComplete="off" aria-invalid={!!errors.email} {...register('email')} /></Field>
        <Field label="Temporary password" htmlFor="u-pass" error={errors.password?.message} className="sm:col-span-2"><Input id="u-pass" type="password" autoComplete="new-password" aria-invalid={!!errors.password} {...register('password')} /></Field>
        <Field label="Role" htmlFor="u-role" error={errors.roleId?.message} className="sm:col-span-2" hint="You can add more roles after creating the user.">
          <Select id="u-role" aria-invalid={!!errors.roleId} {...register('roleId', { setValueAs: (v: string) => (v === '' ? undefined : Number(v)) })}>
            <option value="">Choose a role</option>
            {roles?.map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}
          </Select>
        </Field>
      </form>
    </Modal>
  );
}
