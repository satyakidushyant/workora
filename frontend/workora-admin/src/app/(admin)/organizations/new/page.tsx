'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { usePlans } from '@/features/platform/hooks/usePlatform';
import { createOrganizationSchema, type CreateOrganizationForm } from '@/features/platform/schemas/organization.schema';
import { platformService } from '@/features/platform/services/platform.service';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { PlatformMessages } from '@/features/platform/messages';

const fields = ['name', 'code', 'email', 'phone', 'currency', 'fiscalYearStartMonth', 'planId', 'ownerEmail', 'ownerFirstName', 'ownerLastName'] as const;
const months = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

export default function NewOrganizationPage() {
  const router = useRouter();
  const { data: plans } = usePlans();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, setError, formState: { errors, isSubmitting } } = useForm<CreateOrganizationForm>({
    resolver: zodResolver(createOrganizationSchema),
    defaultValues: { currency: 'INR', fiscalYearStartMonth: 4 },
  });

  const onSubmit = async (values: CreateOrganizationForm) => {
    setFormError(null);
    try {
      const org = await platformService.createOrganization({ ...values, email: values.email || undefined, code: values.code.toUpperCase() });
      toast.success(PlatformMessages.OrganizationCreated, PlatformMessages.InvitationWasSentTo(values.ownerEmail));
      router.push(`/organizations/${org.tenantUuid}`);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <>
      <PageHeader title="New organization" description="Creates the tenant, its first company, the subscription and the owner account." />
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-6">
        {formError && <Alert tone="danger" title={formError} />}
        <Card>
          <CardHeader title="Organization" />
          <CardBody className="grid gap-4 sm:grid-cols-2">
            <Field label="Name" htmlFor="name" error={errors.name?.message}><Input id="name" aria-invalid={!!errors.name} {...register('name')} /></Field>
            <Field label="Code" htmlFor="code" error={errors.code?.message} hint="Short unique code, e.g. ACME"><Input id="code" className="uppercase" aria-invalid={!!errors.code} {...register('code')} /></Field>
            <Field label="Email" htmlFor="email" error={errors.email?.message}><Input id="email" type="email" {...register('email')} /></Field>
            <Field label="Phone" htmlFor="phone" error={errors.phone?.message}><Input id="phone" {...register('phone')} /></Field>
            <Field label="Currency" htmlFor="currency" error={errors.currency?.message}>
              <Select id="currency" {...register('currency')}><option value="INR">INR</option><option value="USD">USD</option><option value="EUR">EUR</option><option value="GBP">GBP</option><option value="AED">AED</option></Select>
            </Field>
            <Field label="Financial year starts in" htmlFor="fy" error={errors.fiscalYearStartMonth?.message}>
              <Select id="fy" {...register('fiscalYearStartMonth', { valueAsNumber: true })}>{months.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}</Select>
            </Field>
            <Field label="Plan" htmlFor="planId" error={errors.planId?.message} className="sm:col-span-2">
              <Select id="planId" aria-invalid={!!errors.planId} defaultValue="" {...register('planId', { valueAsNumber: true })}>
                <option value="" disabled>Choose a plan</option>
                {plans?.filter((p) => p.isActive).map((p) => <option key={p.id} value={p.id}>{p.name}{p.trialDays ? ` (${p.trialDays}-day trial)` : ''}</option>)}
              </Select>
            </Field>
          </CardBody>
        </Card>
        <Card>
          <CardHeader title="Owner" description="Becomes the organization's first TenantAdmin and gets an invitation email." />
          <CardBody className="grid gap-4 sm:grid-cols-2">
            <Field label="First name" htmlFor="ownerFirstName" error={errors.ownerFirstName?.message}><Input id="ownerFirstName" {...register('ownerFirstName')} /></Field>
            <Field label="Last name" htmlFor="ownerLastName" error={errors.ownerLastName?.message}><Input id="ownerLastName" {...register('ownerLastName')} /></Field>
            <Field label="Email" htmlFor="ownerEmail" error={errors.ownerEmail?.message} className="sm:col-span-2"><Input id="ownerEmail" type="email" {...register('ownerEmail')} /></Field>
          </CardBody>
        </Card>
        <div className="flex justify-end gap-2">
          <Button type="button" variant="secondary" onClick={() => router.back()}>Cancel</Button>
          <Button type="submit" loading={isSubmitting}>Create organization</Button>
        </div>
      </form>
    </>
  );
}
