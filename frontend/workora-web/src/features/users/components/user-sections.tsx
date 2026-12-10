'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useMemo, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { useSWRConfig } from 'swr';
import { Can } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { Permissions } from '@workora/shared/constants/permissions';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { useRoles } from '@/features/roles/hooks/useRoles';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { useTenantUuid } from '@/hooks/useTenantUuid';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { formatDate } from '@workora/shared/lib/utils';
import { reloadMe } from '@workora/shared/services/session';
import { useSessionStore } from '@workora/shared/store/session.store';
import { toast } from '@workora/shared/store/toast.store';
import { useUserCompanyAccess } from '../hooks/useUsers';
import { userErrorMessage } from '../messages';
import { editUserSchema, resetPasswordSchema, type EditUserForm, type ResetPasswordForm } from '../schemas/user.schema';
import { usersService } from '../services/users.service';
import type { UserDetail } from '../types';
import { UserMessages } from '@/features/users/messages';
import { canChangeOwnerRole, OwnerRole } from '../owner-role';

/** Revalidates every cached user list and the user, and /auth/me when the user edited their own account. */
function useRefreshUsers(user: UserDetail) {
  const tenant = useTenantUuid();
  const { mutate } = useSWRConfig();
  const myEmail = useSessionStore((s) => s.me?.email);
  return async () => {
    await mutate((key) => Array.isArray(key) && key[0] === 't' && key[1] === tenant && ['users', 'user', 'user-companies', 'roles'].includes(key[2]));
    if (myEmail && myEmail.toLowerCase() === user.email.toLowerCase()) await reloadMe().catch(() => undefined);
  };
}

export function UserProfileCard({ user }: { user: UserDetail }) {
  const refresh = useRefreshUsers(user);
  const canEdit = useHasPermission(Permissions.UsersUpdate);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, setError, reset, formState: { errors, isSubmitting, isDirty } } = useForm<EditUserForm>({
    resolver: zodResolver(editUserSchema),
    defaultValues: { firstName: user.firstName, lastName: user.lastName, employeeId: user.employeeId },
  });
  useEffect(() => reset({ firstName: user.firstName, lastName: user.lastName, employeeId: user.employeeId }), [user.firstName, user.lastName, user.employeeId, reset]);
  const linkedLabel = user.employeeCode ? `${user.fullName} (${user.employeeCode})` : undefined;

  const onSubmit = async (v: EditUserForm) => {
    setFormError(null);
    try {
      await usersService.update(user.id, v);
      toast.success(UserMessages.UserUpdated);
      await refresh();
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['firstName', 'lastName', 'employeeId']);
      setFormError(unmatched ? userErrorMessage(e) : null);
    }
  };

  return (
    <Card>
      <CardHeader title="Profile" />
      <CardBody>
        <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
          {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="First name" htmlFor="p-first" error={errors.firstName?.message}><Input id="p-first" disabled={!canEdit} {...register('firstName')} /></Field>
            <Field label="Last name" htmlFor="p-last" error={errors.lastName?.message}><Input id="p-last" disabled={!canEdit} {...register('lastName')} /></Field>
          </div>
          {canEdit ? (
            <Field label="Linked employee" htmlFor="p-emp" error={errors.employeeId?.message} hint={UserMessages.EmployeeLinkHint}>
              <Controller control={control} name="employeeId" render={({ field }) => (
                <EmployeePicker id="p-emp" withoutLogin initialLabel={linkedLabel} value={field.value ?? null}
                  onChange={(id) => field.onChange(id)} invalid={!!errors.employeeId} />
              )} />
            </Field>
          ) : null}
          <DefinitionList items={[
            { label: 'Email', value: user.email },
            ...(canEdit ? [] : [{ label: 'Linked employee', value: user.employeeCode ? `${user.employeeCode}${user.departmentName ? ` · ${user.departmentName}` : ''}` : 'None' }]),
          ]} />
          {canEdit && <div className="flex justify-end"><Button type="submit" size="sm" disabled={!isDirty} loading={isSubmitting}>Save</Button></div>}
        </form>
      </CardBody>
    </Card>
  );
}

export function UserRolesCard({ user }: { user: UserDetail }) {
  const refresh = useRefreshUsers(user);
  const canAssign = useHasPermission(Permissions.UsersAssignRoles);
  const mayChangeOwner = canChangeOwnerRole(useSessionStore((s) => s.me?.roles));
  const { data: roles, error, isLoading, mutate } = useRoles();
  const current = useMemo(() => new Set(roles?.filter((r) => user.roles.includes(r.name)).map((r) => r.id) ?? []), [roles, user.roles]);
  const [selected, setSelected] = useState<Set<number>>(current);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  useEffect(() => setSelected(new Set(current)), [current]);

  const dirty = selected.size !== current.size || [...selected].some((id) => !current.has(id));
  const toggle = (id: number) => setSelected((s) => { const n = new Set(s); if (n.has(id)) n.delete(id); else n.add(id); return n; });

  const save = async () => {
    setSaving(true);
    setMessage(null);
    try {
      await usersService.assignRoles(user.id, [...selected]);
      toast.success(UserMessages.RolesUpdated, UserMessages.TheyApplyFromUsersNext);
      await refresh();
    } catch (e) {
      setMessage(userErrorMessage(e));
    } finally {
      setSaving(false);
    }
  };

  return (
    <Card>
      <CardHeader title="Roles" description="What the user can do. Permissions come from all selected roles together." />
      <CardBody>
        {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : isLoading || !roles ? <Skeleton className="h-24" /> : (
          <div className="space-y-3">
            {message && <Alert tone="danger" title={message} />}
            <div className="grid gap-3 sm:grid-cols-2">
              {roles.map((r) => (
                <Checkbox
                  key={r.id}
                  id={`role-${r.id}`}
                  type="checkbox"
                  checked={selected.has(r.id)}
                  disabled={!canAssign || saving || (r.name === OwnerRole && !mayChangeOwner)}
                  onChange={() => toggle(r.id)}
                  label={<span className="flex items-center gap-1.5">{r.name}{r.isSystemRole && <Badge>System</Badge>}</span>}
                  hint={r.name === OwnerRole && !mayChangeOwner ? 'Only the organization owner can give or take away this role.' : r.description ?? `${r.permissionCount} permissions`}
                />
              ))}
            </div>
            {canAssign && (
              <div className="flex justify-end gap-2">
                {dirty && <Button size="sm" variant="ghost" onClick={() => setSelected(new Set(current))}>Undo</Button>}
                <Button size="sm" disabled={!dirty || selected.size === 0} loading={saving} onClick={save}>Save roles</Button>
              </div>
            )}
          </div>
        )}
      </CardBody>
    </Card>
  );
}

export function UserCompanyAccessCard({ user }: { user: UserDetail }) {
  const refresh = useRefreshUsers(user);
  const canAssign = useHasPermission(Permissions.UsersAssignRoles);
  // Only companies the signed-in user can use may be granted (Comprehensive Docs §6.2).
  const companies = useSessionStore((s) => s.me?.companies ?? []);
  const { data: access, error, isLoading, mutate } = useUserCompanyAccess(user.id);
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [defaultUuid, setDefaultUuid] = useState<string>('');
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    if (!access) return;
    setSelected(new Set(access.map((a) => a.companyUuid)));
    setDefaultUuid(access.find((a) => a.isDefault)?.companyUuid ?? access[0]?.companyUuid ?? '');
  }, [access]);

  const original = new Set(access?.map((a) => a.companyUuid) ?? []);
  const originalDefault = access?.find((a) => a.isDefault)?.companyUuid ?? '';
  const dirty = defaultUuid !== originalDefault || selected.size !== original.size || [...selected].some((u) => !original.has(u));
  // Companies the user has but the admin cannot see are kept as they are.
  const hidden = access?.filter((a) => !companies.some((c) => c.uuid === a.companyUuid)) ?? [];

  const toggle = (uuid: string) => {
    const n = new Set(selected);
    if (n.has(uuid)) n.delete(uuid); else n.add(uuid);
    setSelected(n);
    // The default must stay one of the selected companies.
    if (!n.has(defaultUuid)) setDefaultUuid([...n][0] ?? '');
  };

  const save = async () => {
    setSaving(true);
    setMessage(null);
    try {
      await usersService.setCompanyAccess(user.id, [...selected], defaultUuid);
      toast.success(UserMessages.CompanyAccessUpdated);
      await mutate();
      await refresh();
    } catch (e) {
      setMessage(userErrorMessage(e));
    } finally {
      setSaving(false);
    }
  };

  return (
    <Card>
      <CardHeader title="Company access" description="Companies the user can switch to. The default company opens after sign-in." />
      <CardBody>
        {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : isLoading || !access ? <Skeleton className="h-24" /> : (
          <div className="space-y-3">
            {message && <Alert tone="danger" title={message} />}
            <ul className="divide-y divide-slate-100 rounded-lg border border-slate-200 dark:divide-slate-800 dark:border-slate-800">
              {companies.map((c) => {
                const on = selected.has(c.uuid);
                return (
                  <li key={c.uuid} className="flex items-center justify-between gap-3 px-3 py-2.5">
                    <Checkbox id={`co-${c.uuid}`} type="checkbox" checked={on} disabled={!canAssign || saving} onChange={() => toggle(c.uuid)} label={<>{c.name} <span className="text-xs text-slate-500">{c.code}</span></>} />
                    <label className="flex items-center gap-1.5 text-xs text-slate-600 dark:text-slate-400">
                      <input type="radio" name="default-company" className="accent-brand-600" checked={defaultUuid === c.uuid} disabled={!on || !canAssign || saving} onChange={() => setDefaultUuid(c.uuid)} />
                      Default
                    </label>
                  </li>
                );
              })}
              {hidden.map((a) => (
                <li key={a.companyUuid} className="px-3 py-2.5 text-sm text-slate-500">{a.name} <span className="text-xs">(you can’t change access to this company)</span></li>
              ))}
            </ul>
            {canAssign && (
              <div className="flex items-center justify-end gap-2">
                {selected.size === 0 && <span className="text-xs text-red-600">Choose at least one company.</span>}
                <Button size="sm" disabled={!dirty || selected.size === 0 || !defaultUuid} loading={saving} onClick={save}>Save access</Button>
              </div>
            )}
          </div>
        )}
      </CardBody>
    </Card>
  );
}

export function UserAccountCard({ user }: { user: UserDetail }) {
  const refresh = useRefreshUsers(user);
  const myEmail = useSessionStore((s) => s.me?.email);
  const isMe = !!myEmail && myEmail.toLowerCase() === user.email.toLowerCase();
  const [confirm, setConfirm] = useState(false);
  const [resetOpen, setResetOpen] = useState(false);

  const [unlocking, setUnlocking] = useState(false);
  const unlock = async () => {
    setUnlocking(true);
    try {
      await usersService.unlock(user.id);
      toast.success(UserMessages.AccountUnlocked, UserMessages.TheyCanSignInAgain);
      await refresh();
    } catch (e) {
      toast.error(UserMessages.CouldNotUnlock, userErrorMessage(e));
    } finally {
      setUnlocking(false);
    }
  };

  const toggleActive = async () => {
    try {
      await usersService.setActive(user.id, !user.isActive);
      toast.success(user.isActive ? UserMessages.UserDeactivated : UserMessages.UserActivated);
      await refresh();
    } catch (e) {
      toast.error(UserMessages.CouldNotChangeStatus, userErrorMessage(e));
      throw e;
    }
  };

  return (
    <Card>
      <CardHeader title="Account" />
      <CardBody className="space-y-4">
        <DefinitionList items={[
          { label: 'Status', value: <Badge tone={user.isActive ? 'success' : 'neutral'}>{user.isActive ? 'Active' : 'Inactive'}</Badge> },
          { label: 'Sign-in', value: user.isLockedOut ? <Badge tone="danger">Locked until {formatDate(user.lockoutEnd, 'dd MMM, HH:mm')}</Badge> : `${user.failedLoginAttempts} failed attempts` },
          { label: 'Added', value: formatDate(user.createdAt) },
        ]} />
        <div className="flex flex-wrap gap-2">
          <Can permission={Permissions.UsersManage}>
            <Button size="sm" variant="secondary" onClick={() => setResetOpen(true)}>Set new password</Button>
          </Can>
          {user.isLockedOut && (
            <Can permission={Permissions.UsersDeactivate}>
              <Button size="sm" variant="secondary" loading={unlocking} onClick={unlock}>{UserMessages.Unlock}</Button>
            </Can>
          )}
          <Can permission={Permissions.UsersDeactivate}>
            <Button size="sm" variant={user.isActive ? 'danger' : 'primary'} disabled={isMe} title={isMe ? 'You cannot deactivate your own account' : undefined} onClick={() => setConfirm(true)}>
              {user.isActive ? 'Deactivate' : 'Activate'}
            </Button>
          </Can>
        </div>
      </CardBody>
      <ConfirmModal
        open={confirm}
        onOpenChange={setConfirm}
        title={user.isActive ? `Deactivate ${user.fullName}?` : `Activate ${user.fullName}?`}
        description={user.isActive ? 'They are signed out and cannot sign in until the account is activated again.' : 'They can sign in again.'}
        confirmLabel={user.isActive ? 'Deactivate' : 'Activate'}
        danger={user.isActive}
        onConfirm={toggleActive}
      />
      <ResetPasswordModal user={user} open={resetOpen} onOpenChange={setResetOpen} />
    </Card>
  );
}

function ResetPasswordModal({ user, open, onOpenChange }: { user: UserDetail; open: boolean; onOpenChange: (v: boolean) => void }) {
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<ResetPasswordForm>({ resolver: zodResolver(resetPasswordSchema) });
  const onSubmit = async (v: ResetPasswordForm) => {
    setFormError(null);
    try {
      await usersService.resetPassword(user.id, v.newPassword);
      toast.success(UserMessages.PasswordChanged, UserMessages.UsersOtherSessionsWereSigned);
      reset();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['newPassword']);
      setFormError(unmatched ? userErrorMessage(e) : null);
    }
  };
  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={`Set a new password for ${user.fullName}`}
      description="Share it with them securely."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="pw-form" loading={isSubmitting}>Save password</Button></>}
    >
      <form id="pw-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label="New password" htmlFor="pw-new" error={errors.newPassword?.message}><Input id="pw-new" type="password" autoComplete="new-password" {...register('newPassword')} /></Field>
        <Field label="Confirm password" htmlFor="pw-confirm" error={errors.confirmPassword?.message}><Input id="pw-confirm" type="password" autoComplete="new-password" {...register('confirmPassword')} /></Field>
      </form>
    </Modal>
  );
}
