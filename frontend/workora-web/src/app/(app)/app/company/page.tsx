'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { reloadMe } from '@workora/shared/services/session';
import { toast } from '@workora/shared/store/toast.store';
import { LogoCard } from '@/features/company-profile/components/logo-card';
import { CompanyProfileMessages as Msg } from '@/features/company-profile/messages';
import { companyProfileSchema, toProfileRequest, type CompanyProfileForm } from '@/features/company-profile/schema';
import { CompanyNote, SetupGuard } from '@/features/company-setup/components/setup-layout';
import { useActiveCompanyRecord } from '@/features/company-setup/hooks/useCompanySetup';
import { companySetupService as svc } from '@/features/company-setup/services/company-setup.service';
import { INDIAN_STATES } from '@/features/company-setup/states';
import type { CompanyRecord } from '@/features/company-setup/types';
import { MonthNames } from '@/features/financial-years/messages';

const CURRENCIES = ['INR', 'USD', 'EUR', 'GBP', 'AED', 'SGD'];
const FIELDS = ['name', 'email', 'phone', 'website', 'address', 'currency', 'fiscalYearStartMonth', 'stateCode', 'registrationNumber', 'taxId',
  'tan', 'gstin', 'pfEstablishmentCode', 'esicEmployerCode', 'ptRegistrationNumber', 'taxSignatoryName', 'taxSignatoryDesignation'] as const;

const toForm = (c: CompanyRecord): CompanyProfileForm => ({
  name: c.name, email: c.email ?? '', phone: c.phone ?? '', website: c.website ?? '', address: c.address ?? '', currency: c.currency,
  fiscalYearStartMonth: c.fiscalYearStartMonth, stateCode: c.stateCode ?? '', registrationNumber: c.registrationNumber ?? '', taxId: c.taxId ?? '',
  tan: c.tan ?? '', gstin: c.gstin ?? '', pfEstablishmentCode: c.pfEstablishmentCode ?? '', esicEmployerCode: c.esicEmployerCode ?? '',
  ptRegistrationNumber: c.ptRegistrationNumber ?? '', taxSignatoryName: c.taxSignatoryName ?? '', taxSignatoryDesignation: c.taxSignatoryDesignation ?? '',
});

function CompanyProfile() {
  const { data, error, isLoading, mutate } = useActiveCompanyRecord();
  const canEdit = useHasPermission(Permissions.CompanyManage);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isDirty, isSubmitting } } = useForm<CompanyProfileForm>({
    resolver: zodResolver(companyProfileSchema),
  });
  useEffect(() => { if (data) reset(toForm(data)); }, [data, reset]);

  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <Skeleton className="h-96" />;

  const indian = watch('currency') === 'INR';
  const onSubmit = async (v: CompanyProfileForm) => {
    setFormError(null);
    try {
      const saved = await svc.updateActiveCompany({ ...toProfileRequest(v), version: data.version });
      await mutate(saved, { revalidate: false });
      reset(toForm(saved));
      if (saved.name !== data.name) await reloadMe();
      toast.success(Msg.Saved);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, FIELDS) ?? null);
    }
  };

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description} />
      <CompanyNote />
      {!canEdit && <div className="mb-4"><Alert tone="info" title={Msg.ReadOnly} /></div>}
      <div className="mb-6"><LogoCard company={data} canEdit={canEdit} onSaved={(c) => mutate(c, { revalidate: false })} /></div>
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-6">
        {formError && <Alert tone="danger" title={Msg.SaveFailed}>{formError}</Alert>}
        <fieldset disabled={!canEdit} className="space-y-6">
          <Card>
            <CardHeader title={Msg.Basics} />
            <div className="grid gap-4 p-4 sm:grid-cols-2">
              <Field label={Msg.Name} htmlFor="cp-name" error={errors.name?.message}><Input id="cp-name" maxLength={200} {...register('name')} /></Field>
              <Field label={Msg.Code} htmlFor="cp-code" hint={Msg.CodeHint}><Input id="cp-code" value={data.code} readOnly disabled /></Field>
              <Field label={Msg.Email} htmlFor="cp-email" error={errors.email?.message}><Input id="cp-email" type="email" {...register('email')} /></Field>
              <Field label={Msg.Phone} htmlFor="cp-phone" error={errors.phone?.message}><Input id="cp-phone" {...register('phone')} /></Field>
              <Field label={Msg.Website} htmlFor="cp-web" error={errors.website?.message}><Input id="cp-web" placeholder="https://" {...register('website')} /></Field>
              <Field label={Msg.State} htmlFor="cp-state" error={errors.stateCode?.message}>
                <Select id="cp-state" {...register('stateCode')}>
                  <option value="">{Msg.NoState}</option>
                  {INDIAN_STATES.map((s) => <option key={s.code} value={s.code}>{s.name}</option>)}
                </Select>
              </Field>
              <Field label={Msg.Currency} htmlFor="cp-cur" error={errors.currency?.message}>
                <Select id="cp-cur" {...register('currency')}>
                  {[...new Set([...CURRENCIES, data.currency])].map((c) => <option key={c}>{c}</option>)}
                </Select>
              </Field>
              <Field label={Msg.FiscalYear} htmlFor="cp-fy" error={errors.fiscalYearStartMonth?.message}>
                <Select id="cp-fy" {...register('fiscalYearStartMonth', { valueAsNumber: true })}>
                  {MonthNames.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}
                </Select>
              </Field>
              <Field label={Msg.Address} htmlFor="cp-addr" error={errors.address?.message} className="sm:col-span-2">
                <Textarea id="cp-addr" rows={3} maxLength={500} {...register('address')} />
              </Field>
            </div>
          </Card>
          <Card>
            <CardHeader title={Msg.Statutory} description={Msg.StatutoryHint} />
            <div className="grid gap-4 p-4 sm:grid-cols-2">
              <Field label={indian ? Msg.Cin : Msg.RegistrationNumber} htmlFor="cp-cin" hint={indian ? Msg.CinHint : undefined} error={errors.registrationNumber?.message}>
                <Input id="cp-cin" className="uppercase" {...register('registrationNumber')} />
              </Field>
              <Field label={indian ? Msg.Pan : Msg.TaxId} htmlFor="cp-pan" error={errors.taxId?.message}><Input id="cp-pan" className="uppercase" {...register('taxId')} /></Field>
              <Field label={Msg.Tan} htmlFor="cp-tan" error={errors.tan?.message}><Input id="cp-tan" className="uppercase" {...register('tan')} /></Field>
              <Field label={Msg.Gstin} htmlFor="cp-gstin" error={errors.gstin?.message}><Input id="cp-gstin" className="uppercase" {...register('gstin')} /></Field>
              <Field label={Msg.Pf} htmlFor="cp-pf" error={errors.pfEstablishmentCode?.message}><Input id="cp-pf" className="uppercase" {...register('pfEstablishmentCode')} /></Field>
              <Field label={Msg.Esic} htmlFor="cp-esic" error={errors.esicEmployerCode?.message}><Input id="cp-esic" inputMode="numeric" {...register('esicEmployerCode')} /></Field>
              <Field label={Msg.Pt} htmlFor="cp-pt" error={errors.ptRegistrationNumber?.message}><Input id="cp-pt" className="uppercase" {...register('ptRegistrationNumber')} /></Field>
              <Field label={Msg.SignatoryName} htmlFor="cp-sig" hint={Msg.SignatoryHint} error={errors.taxSignatoryName?.message}><Input id="cp-sig" maxLength={150} {...register('taxSignatoryName')} /></Field>
              <Field label={Msg.SignatoryDesignation} htmlFor="cp-sigd" error={errors.taxSignatoryDesignation?.message}><Input id="cp-sigd" maxLength={100} {...register('taxSignatoryDesignation')} /></Field>
            </div>
          </Card>
        </fieldset>
        {canEdit && (
          <div className="flex gap-2">
            <Button type="submit" loading={isSubmitting} disabled={!isDirty}>{Msg.Save}</Button>
            <Button type="button" variant="secondary" disabled={!isDirty || isSubmitting} onClick={() => { setFormError(null); reset(toForm(data)); }}>{Msg.Discard}</Button>
          </div>
        )}
      </form>
    </>
  );
}

export default function CompanyProfilePage() {
  return <SetupGuard module={ModuleCodes.Company} permission={Permissions.CompanyView}><CompanyProfile /></SetupGuard>;
}
