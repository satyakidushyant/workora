'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useRouter } from 'next/navigation';
import { useEffect, useMemo, useState } from 'react';
import { useForm, type Resolver } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Modal } from '@workora/shared/components/ui/modal';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { OpenAsOrganizationMessages } from '@/features/support/messages';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { ApiError } from '@workora/shared/lib/api-error';
import { useSupportTargets } from '@/features/support/support-target.store';
import { toast } from '@workora/shared/store/toast.store';
import { noReasonSchema, organizationProfileSchema, statusReasonSchema, supportReasonSchema, subscriptionSchema, type OrganizationProfileForm, type StatusReasonForm, type SubscriptionForm, type SupportReasonForm } from '../schemas/organization.schema';
import { platformService } from '../services/platform.service';
import type { Plan, TenantProfile } from '../types';
import { OrganizationLimits, OrganizationProfileMessages as PM, PlatformMessages } from '@/features/platform/messages';

/** Asks for the support reason (and, for staff who may write, Allow changes), then opens the support view of the organization. */
export function SupportEntryModal({ org, open, onOpenChange }: { org: TenantProfile; open: boolean; onOpenChange: (v: boolean) => void }) {
  const router = useRouter();
  const canWrite = useHasPermission('superadmin.tenant.write');
  const { register, handleSubmit, formState: { errors } } = useForm<SupportReasonForm>({ resolver: zodResolver(supportReasonSchema), defaultValues: { reason: '', allowChanges: false } });

  const onSubmit = ({ reason, allowChanges }: SupportReasonForm) => {
    useSupportTargets.getState().open({ tenantUuid: org.uuid, tenantName: org.name, reason, allowChanges: canWrite && allowChanges });
    onOpenChange(false);
    router.push(`/organizations/${org.uuid}/support`);
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={`Support view of ${org.name}`}
      description="Your reason is sent with every request and recorded in the organization's support access log. Read-only unless you allow changes."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="support-form">Open support view</Button></>}
    >
      <form id="support-form" onSubmit={handleSubmit(onSubmit)} noValidate>
        <Field label="Reason" htmlFor="reason" error={errors.reason?.message}>
          <Textarea id="reason" placeholder="e.g. Ticket #1234: payroll totals look wrong" aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
        {canWrite && (
          <Checkbox className="mt-4" label={OpenAsOrganizationMessages.AllowChanges} hint="Lets you unlock accounts, activate or deactivate users and send password links from the Users tab." {...register('allowChanges')} />
        )}
      </form>
    </Modal>
  );
}

/** Suspend, reactivate or cancel an organization. */
export function StatusActionModal({ org, action, onClose, onDone }: {
  org: TenantProfile; action: 'suspend' | 'reactivate' | 'cancel' | null; onClose: () => void; onDone: (p: TenantProfile) => void;
}) {
  const [busy, setBusy] = useState(false);
  const { register, handleSubmit, reset, formState: { errors } } = useForm<StatusReasonForm>({
    resolver: (action === 'reactivate' ? zodResolver(noReasonSchema) : zodResolver(statusReasonSchema)) as Resolver<StatusReasonForm>,
  });
  if (!action) return null;

  const copy = {
    suspend: { title: `Suspend ${org.name}?`, text: 'Users are signed out and cannot sign in until the organization is reactivated.', button: 'Suspend', danger: true },
    reactivate: { title: `Reactivate ${org.name}?`, text: 'Users can sign in again.', button: 'Reactivate', danger: false },
    cancel: { title: `Cancel ${org.name}?`, text: 'The organization is closed. Its data is kept for the retention period and can be exported.', button: 'Cancel organization', danger: true },
  }[action];

  const onSubmit = async ({ reason }: { reason?: string }) => {
    setBusy(true);
    try {
      const profile = await platformService.changeStatus(org.uuid, action, reason);
      toast.success(PlatformMessages.Organization(action === 'reactivate' ? 'reactivated' : action === 'suspend' ? 'suspended' : 'cancelled'));
      reset();
      onDone(profile);
    } catch {
      // The interceptor shows the error.
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal
      open
      onOpenChange={(v) => !v && onClose()}
      title={copy.title}
      description={copy.text}
      footer={<><Button variant="secondary" onClick={onClose}>Back</Button><Button type="submit" form="status-form" variant={copy.danger ? 'danger' : 'primary'} loading={busy}>{copy.button}</Button></>}
    >
      <form id="status-form" onSubmit={handleSubmit(onSubmit)}>
        {action !== 'reactivate' && (
          <Field label={PM.ReasonLabel} htmlFor="status-reason" error={errors.reason?.message}>
            <Textarea id="status-reason" maxLength={OrganizationLimits.ReasonMax} aria-invalid={!!errors.reason} {...register('reason')} />
          </Field>
        )}
      </form>
    </Modal>
  );
}

const profileFields = ['name', 'legalName', 'primaryEmail', 'phone', 'countryCode', 'timeZone'] as const;

/** The time zones the browser knows, with the organization's own first if it is missing. */
const timeZones = (current: string) => {
  const all = typeof Intl.supportedValuesOf === 'function' ? Intl.supportedValuesOf('timeZone') : ['Asia/Kolkata', 'UTC'];
  return all.includes(current) ? all : [current, ...all];
};

/** The country's name for a two-letter code, when the browser knows it. */
const countryName = (code: string) => {
  if (!/^[A-Za-z]{2}$/.test(code)) return undefined;
  try { return new Intl.DisplayNames(['en'], { type: 'region' }).of(code.toUpperCase()); } catch { return undefined; }
};

/** Changes an organization's name, contact details, country and time zone (FR-02.4). */
export function EditProfileModal({ org, open, onOpenChange, onDone }: {
  org: TenantProfile; open: boolean; onOpenChange: (v: boolean) => void; onDone: (p: TenantProfile) => void;
}) {
  const values = (): OrganizationProfileForm => ({
    name: org.name, legalName: org.legalName ?? '', primaryEmail: org.primaryEmail, phone: org.phone ?? '', countryCode: org.countryCode, timeZone: org.timeZone,
  });
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<OrganizationProfileForm>({
    resolver: zodResolver(organizationProfileSchema), defaultValues: values(),
  });
  // eslint-disable-next-line react-hooks/exhaustive-deps
  useEffect(() => { if (open) reset(values()); }, [open, org, reset]);
  const zones = useMemo(() => timeZones(org.timeZone), [org.timeZone]);
  const country = countryName(watch('countryCode'));

  const onSubmit = async (form: OrganizationProfileForm) => {
    try {
      const { profile, message } = await platformService.updateProfile(org.uuid, {
        name: form.name, legalName: form.legalName || null, primaryEmail: form.primaryEmail, phone: form.phone || null,
        countryCode: form.countryCode.toUpperCase(), timeZone: form.timeZone,
      });
      toast.success(message || PM.Saved);
      onDone(profile);
      onOpenChange(false);
    } catch (e) {
      const rest = applyServerErrors(e, setError, profileFields);
      if (rest) toast.error(rest);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={PM.Title(org.name)} description={PM.Text}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{PM.Cancel}</Button>
        <Button type="submit" form="profile-form" loading={isSubmitting}>{PM.Save}</Button></>}>
      <form id="profile-form" className="grid gap-4 sm:grid-cols-2" onSubmit={handleSubmit(onSubmit)} noValidate>
        <Field label={PM.Name} htmlFor="op-name" error={errors.name?.message}>
          <Input id="op-name" maxLength={OrganizationLimits.NameMax} aria-invalid={!!errors.name} {...register('name')} />
        </Field>
        <Field label={PM.LegalName} htmlFor="op-legal" error={errors.legalName?.message}>
          <Input id="op-legal" maxLength={OrganizationLimits.LegalNameMax} aria-invalid={!!errors.legalName} {...register('legalName')} />
        </Field>
        <Field label={PM.Email} htmlFor="op-email" error={errors.primaryEmail?.message}>
          <Input id="op-email" type="email" maxLength={OrganizationLimits.EmailMax} aria-invalid={!!errors.primaryEmail} {...register('primaryEmail')} />
        </Field>
        <Field label={PM.Phone} htmlFor="op-phone" error={errors.phone?.message}>
          <Input id="op-phone" type="tel" maxLength={OrganizationLimits.PhoneMax} aria-invalid={!!errors.phone} {...register('phone')} />
        </Field>
        <Field label={PM.Country} htmlFor="op-country" error={errors.countryCode?.message} hint={country ?? PM.CountryHint}>
          <Input id="op-country" maxLength={2} className="uppercase" aria-invalid={!!errors.countryCode} {...register('countryCode')} />
        </Field>
        <Field label={PM.TimeZone} htmlFor="op-zone" error={errors.timeZone?.message}>
          <Select id="op-zone" aria-invalid={!!errors.timeZone} {...register('timeZone')}>
            {zones.map((z) => <option key={z} value={z}>{z}</option>)}
          </Select>
        </Field>
      </form>
    </Modal>
  );
}

const subscriptionFields = ['planId', 'status', 'endDate', 'seatLimit', 'companyLimit'] as const;

export function SubscriptionModal({ org, plans, open, onOpenChange, onDone }: {
  org: TenantProfile; plans: Plan[]; open: boolean; onOpenChange: (v: boolean) => void; onDone: (p: TenantProfile) => void;
}) {
  const [formError, setFormError] = useState<string | null>(null);
  const sub = org.subscription;
  const { register, handleSubmit, setError, formState: { errors, isSubmitting } } = useForm<SubscriptionForm>({
    resolver: zodResolver(subscriptionSchema),
    values: {
      planId: sub.planId ?? 0,
      status: sub.status === 'Trial' ? 'Trial' : 'Active',
      endDate: sub.endDate ?? '',
      seatLimit: sub.seatLimit?.toString() ?? '',
      companyLimit: sub.companyLimit?.toString() ?? '',
    },
  });

  const onSubmit = async (v: SubscriptionForm) => {
    setFormError(null);
    try {
      const profile = await platformService.changeSubscription(org.uuid, {
        planId: v.planId,
        status: v.status,
        endDate: v.endDate || null,
        seatLimit: v.seatLimit ? Number(v.seatLimit) : null,
        companyLimit: v.companyLimit ? Number(v.companyLimit) : null,
      });
      toast.success(PlatformMessages.SubscriptionUpdated);
      onDone(profile);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, subscriptionFields) ?? ApiError.from(e).message);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Change subscription"
      description="Leave limits empty to use the plan's limits."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="sub-form" loading={isSubmitting}>Save</Button></>}
    >
      <form id="sub-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{formError}</p>}
        <Field label="Plan" htmlFor="sub-plan" error={errors.planId?.message} className="sm:col-span-2">
          <Select id="sub-plan" {...register('planId', { valueAsNumber: true })}>
            {plans.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </Select>
        </Field>
        <Field label="Status" htmlFor="sub-status"><Select id="sub-status" {...register('status')}><option>Active</option><option>Trial</option></Select></Field>
        <Field label="End date" htmlFor="sub-end" error={errors.endDate?.message}><Input id="sub-end" type="date" {...register('endDate')} /></Field>
        <Field label="Employee limit" htmlFor="sub-seats" error={errors.seatLimit?.message}><Input id="sub-seats" inputMode="numeric" {...register('seatLimit')} /></Field>
        <Field label="Company limit" htmlFor="sub-companies" error={errors.companyLimit?.message}><Input id="sub-companies" inputMode="numeric" {...register('companyLimit')} /></Field>
      </form>
    </Modal>
  );
}
