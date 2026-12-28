'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { formatDate } from '@workora/shared/lib/utils';
import { financialYearLabel } from '../format';
import { useRefreshCompliance } from '../hooks/useCompliance';
import { declarationSchema, type DeclarationForm as Form } from '../schemas/compliance.schema';
import { complianceService as svc } from '../services/compliance.service';
import { ELSEWHERE, RentCity, type MyTaxDeclaration, type RentCityCode } from '../types';
import { DeclarationStatusBadge } from './declaration-status';
import { ComplianceMessages } from '@/features/compliance/messages';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
const fields = ['regime', 'section80C', 'section80D', 'rentPaidAnnual', 'homeLoanInterest', 'otherDeductions', 'rentCity', 'previousEmployerIncome', 'previousEmployerTax'];

/** The employee's own declaration for a tax year. */
export function DeclarationFormCard({ data }: { data: MyTaxDeclaration }) {
  const refresh = useRefreshCompliance();
  const d = data.declaration;
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, watch, setError, formState: { errors, isSubmitting, isDirty } } = useForm<Form>({ resolver: zodResolver(declarationSchema) });

  useEffect(() => {
    setFormError(null);
    reset({
      regime: d?.regime ?? 2,
      section80C: d?.section80C ?? 0,
      section80D: d?.section80D ?? 0,
      rentPaidAnnual: d?.rentPaidAnnual ?? 0,
      homeLoanInterest: d?.homeLoanInterest ?? 0,
      otherDeductions: d?.otherDeductions ?? 0,
      rentCity: d?.rentCity ?? 0,
      previousEmployerIncome: d?.previousEmployerIncome ?? 0,
      previousEmployerTax: d?.previousEmployerTax ?? 0,
    });
  }, [d, reset]);

  const oldRegime = Number(watch('regime')) === 1;
  const locked = !data.canEdit;

  const onSubmit = async (v: Form) => {
    setFormError(null);
    try {
      await svc.submitMyDeclaration({ financialYearStart: data.financialYearStart, ...v, regime: Number(v.regime) as 1 | 2, rentCity: (v.rentCity || null) as RentCityCode | null });
      toast.success(d ? ComplianceMessages.DeclarationUpdated : ComplianceMessages.DeclarationSubmitted, ComplianceMessages.HRWillVerifyIt);
      await refresh();
    } catch (err) {
      setFormError(applyServerErrors(err, setError, fields));
    }
  };

  const amount = (name: keyof Form, label: string, hint?: string) => (
    <Field label={label} htmlFor={`dc-${name}`} error={errors[name]?.message} hint={hint}>
      <Input id={`dc-${name}`} type="number" min={0} step="1" disabled={locked} aria-invalid={!!errors[name]} {...register(name, num)} />
    </Field>
  );

  return (
    <Card>
      <CardHeader
        title={`Investment declaration ${financialYearLabel(data.financialYearStart)}`}
        description={d ? `Submitted ${formatDate(d.submittedAt)}` : 'Tell HR how you plan to save tax this year, so less tax is deducted each month.'}
        actions={d && <DeclarationStatusBadge status={d.status} />}
      />
      <CardBody>
        <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
          {formError && <Alert tone="danger" title={formError} />}
          {d?.status === 3 && <Alert tone="warning" title="HR sent this back">{d.reviewerComments ?? 'Please check the amounts and submit again.'}</Alert>}
          {d?.status === 2 && <Alert tone="info" title="Verified by HR">To change it, ask HR to reopen it.</Alert>}
          {locked && d?.status !== 2 && <Alert tone="info" title="This year is closed">Declarations can be made for the current and next financial year.</Alert>}
          <Field label="Tax regime" htmlFor="dc-regime" error={errors.regime?.message} hint="The new regime has lower rates but allows almost no deductions. Payroll works out your monthly TDS from the regime and amounts you declare here (a rejected declaration counts as the new regime).">
            <Select id="dc-regime" className="sm:w-64" disabled={locked} {...register('regime', { valueAsNumber: true })}>
              <option value={2}>New regime</option>
              <option value={1}>Old regime</option>
            </Select>
          </Field>
          {oldRegime ? (
            <div className="grid gap-4 sm:grid-cols-2">
              {amount('section80C', 'Section 80C', 'PF, PPF, ELSS, life insurance, tuition fees. Up to 1,50,000.')}
              {amount('section80D', 'Section 80D', 'Health insurance premiums. Up to 1,00,000.')}
              {amount('rentPaidAnnual', 'Rent paid in the year', 'For house rent allowance exemption.')}
              <Field label="City you rent in" htmlFor="dc-rentCity" error={errors.rentCity?.message} hint="Delhi means Delhi itself, not Noida or Gurugram. Bengaluru, Hyderabad, Pune and Ahmedabad count from 2026-27.">
                <Select id="dc-rentCity" disabled={locked} {...register('rentCity', { valueAsNumber: true })}>
                  <option value={0}>{ELSEWHERE}</option>
                  {Object.entries(RentCity).map(([k, name]) => <option key={k} value={k}>{name}</option>)}
                </Select>
              </Field>
              {amount('homeLoanInterest', 'Home loan interest', 'Self-occupied house. Up to 2,00,000.')}
              {amount('otherDeductions', 'Other deductions', 'For example 80E education loan interest or 80G donations.')}
            </div>
          ) : (
            <p className="text-sm text-slate-500">The new regime has no deductions to fill in.</p>
          )}
          <fieldset className="space-y-3 border-t border-slate-200 pt-4 dark:border-slate-800">
            <legend className="sr-only">Earlier employer this year</legend>
            <div>
              <p className="text-sm font-semibold text-slate-900 dark:text-slate-100">Earlier employer this year</p>
              <p className="text-sm text-slate-500">Fill this in if you worked somewhere else since April. Leave out other companies of this organization: their pay is counted already.</p>
            </div>
            <div className="grid gap-4 sm:grid-cols-2">
              {amount('previousEmployerIncome', 'Taxable salary there', 'After exemptions, before the standard deduction.')}
              {amount('previousEmployerTax', 'Tax they deducted (TDS)', 'From their last payslip or tax certificate.')}
            </div>
          </fieldset>
          {!locked && (
            <div className="flex justify-end">
              <Button type="submit" loading={isSubmitting} disabled={!!d && d.status === 1 && !isDirty}>{d ? 'Submit again' : 'Submit'}</Button>
            </div>
          )}
        </form>
      </CardBody>
    </Card>
  );
}
