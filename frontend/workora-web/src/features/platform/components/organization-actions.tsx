'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { Button } from '@/components/ui/button';
import { Field, Input, Select, Textarea } from '@/components/ui/input';
import { Modal } from '@/components/ui/modal';
import { clearDataCache } from '@/lib/navigation';
import { applyServerErrors } from '@/lib/form-errors';
import { ApiError } from '@/lib/api-error';
import { useSessionStore } from '@/store/session.store';
import { useSupportModeStore } from '@/store/support-mode.store';
import { toast } from '@/store/toast.store';
import { supportReasonSchema, subscriptionSchema, type SubscriptionForm } from '../schemas/organization.schema';
import { platformService } from '../services/platform.service';
import type { Plan, TenantProfile } from '../types';

/** Opens the organization in support mode: every request then carries X-Tenant-Id and the reason. */
export function SupportEntryModal({ org, open, onOpenChange }: { org: TenantProfile; open: boolean; onOpenChange: (v: boolean) => void }) {
  const router = useRouter();
  const { register, handleSubmit, formState: { errors } } = useForm<{ reason: string }>({ resolver: zodResolver(supportReasonSchema) });

  const onSubmit = ({ reason }: { reason: string }) => {
    useSupportModeStore.getState().enter({ tenantUuid: org.uuid, tenantName: org.name, reason });
    clearDataCache();
    useSessionStore.setState({ me: null, status: 'idle' });
    router.push('/app/dashboard');
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={`View ${org.name} as support`}
      description="Your reason is sent with every request and recorded in the organization's support access log."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="support-form">Open organization</Button></>}
    >
      <form id="support-form" onSubmit={handleSubmit(onSubmit)} noValidate>
        <Field label="Reason" htmlFor="reason" error={errors.reason?.message}>
          <Textarea id="reason" placeholder="e.g. Ticket #1234: payroll totals look wrong" aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}

const reasonSchema = z.object({ reason: z.string().trim().max(500).optional() });

/** Suspend, reactivate or cancel an organization. */
export function StatusActionModal({ org, action, onClose, onDone }: {
  org: TenantProfile; action: 'suspend' | 'reactivate' | 'cancel' | null; onClose: () => void; onDone: (p: TenantProfile) => void;
}) {
  const [busy, setBusy] = useState(false);
  const { register, handleSubmit, reset } = useForm<{ reason?: string }>({ resolver: zodResolver(reasonSchema) });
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
      toast.success(`Organization ${action === 'reactivate' ? 'reactivated' : action === 'suspend' ? 'suspended' : 'cancelled'}`);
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
          <Field label="Reason (shown to the organization admin)" htmlFor="status-reason">
            <Textarea id="status-reason" {...register('reason')} />
          </Field>
        )}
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
      toast.success('Subscription updated');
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
