'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { staffName } from '../format';
import { RoleHints, StaffLimits, StaffMessages as Msg } from '../messages';
import { inviteStaffSchema, type InviteStaffForm } from '../schemas/staff.schema';
import { staffService as svc } from '../services/staff.service';
import { PlatformRoles, type PlatformRole, type StaffUser } from '../types';

const FIELDS = ['email', 'firstName', 'lastName', 'role'] as const;

/** Invites a new staff member. */
export function InviteStaffModal({ open, onOpenChange, onDone }: { open: boolean; onOpenChange: (v: boolean) => void; onDone: () => void }) {
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<InviteStaffForm>({
    resolver: zodResolver(inviteStaffSchema), defaultValues: { email: '', firstName: '', lastName: '', role: 'PlatformSupport' },
  });
  const role = watch('role');
  useEffect(() => { if (!open) reset(); }, [open, reset]);

  const onSubmit = async (form: InviteStaffForm) => {
    try {
      const { message } = await svc.invite({ ...form, email: form.email.trim() });
      toast.success(message || Msg.Done);
      onOpenChange(false);
      onDone();
    } catch (e) {
      const rest = applyServerErrors(e, setError, FIELDS);
      if (rest) toast.error(rest);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.InviteTitle} description={Msg.InviteText}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button type="submit" form="invite-staff" loading={isSubmitting}>{Msg.SendInvitation}</Button></>}>
      <form id="invite-staff" className="grid gap-4 sm:grid-cols-2" onSubmit={handleSubmit(onSubmit)} noValidate>
        <Field label={Msg.Email} htmlFor="st-email" error={errors.email?.message} className="sm:col-span-2">
          <Input id="st-email" type="email" autoComplete="off" maxLength={StaffLimits.EmailMax} aria-invalid={!!errors.email} {...register('email')} />
        </Field>
        <Field label={Msg.FirstName} htmlFor="st-first" error={errors.firstName?.message}>
          <Input id="st-first" maxLength={StaffLimits.NameMax} aria-invalid={!!errors.firstName} {...register('firstName')} />
        </Field>
        <Field label={Msg.LastName} htmlFor="st-last" error={errors.lastName?.message}>
          <Input id="st-last" maxLength={StaffLimits.NameMax} aria-invalid={!!errors.lastName} {...register('lastName')} />
        </Field>
        <Field label={Msg.Role} htmlFor="st-role" error={errors.role?.message} hint={RoleHints[role]} className="sm:col-span-2">
          <Select id="st-role" {...register('role')}>{PlatformRoles.map((r) => <option key={r} value={r}>{r}</option>)}</Select>
        </Field>
      </form>
    </Modal>
  );
}

/** Gives a staff account another platform role. */
export function ChangeRoleModal({ user, onClose, onDone }: { user: StaffUser | null; onClose: () => void; onDone: () => void }) {
  const [role, setRole] = useState<PlatformRole>('PlatformSupport');
  const [busy, setBusy] = useState(false);
  useEffect(() => { if (user && user.role) setRole(user.role); }, [user]);
  if (!user) return null;

  const save = async () => {
    setBusy(true);
    try {
      const { message } = await svc.changeRole(user.uuid, role);
      toast.success(message || Msg.Done);
      onClose();
      onDone();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open onOpenChange={(v) => { if (!v) onClose(); }} title={Msg.ChangeRoleTitle(staffName(user))} description={Msg.ChangeRoleText}
      footer={<><Button variant="secondary" onClick={onClose}>{Msg.Cancel}</Button>
        <Button onClick={save} loading={busy} disabled={role === user.role}>{Msg.Save}</Button></>}>
      <Field label={Msg.Role} htmlFor="st-new-role" hint={RoleHints[role]}>
        <Select id="st-new-role" value={role} onChange={(e) => setRole(e.target.value as PlatformRole)}>
          {PlatformRoles.map((r) => <option key={r} value={r}>{r}</option>)}
        </Select>
      </Field>
    </Modal>
  );
}

export type StaffAction = 'deactivate' | 'activate' | 'resend';

/** Asks before deactivating, activating or sending a new invitation. */
export function StaffActionConfirm({ user, action, onClose, onDone }: { user: StaffUser | null; action: StaffAction | null; onClose: () => void; onDone: () => void }) {
  if (!user || !action) return null;
  const name = staffName(user);
  const copy = {
    deactivate: { title: Msg.DeactivateTitle(name), text: Msg.DeactivateText, label: Msg.Deactivate, danger: true, run: svc.deactivate },
    activate: { title: Msg.ActivateTitle(name), text: Msg.ActivateText, label: Msg.Activate, danger: false, run: svc.activate },
    resend: { title: Msg.ResendTitle(name), text: Msg.ResendText, label: Msg.Send, danger: false, run: svc.resendInvitation },
  }[action];

  const confirm = async () => {
    try {
      const { message } = await copy.run(user.uuid);
      toast.success(message || Msg.Done);
      onDone();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  return <ConfirmModal open onOpenChange={(v) => { if (!v) onClose(); }} title={copy.title} description={copy.text} confirmLabel={copy.label}
    danger={copy.danger} onConfirm={confirm} />;
}
