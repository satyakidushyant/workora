'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { DefinitionList } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { formatMoney } from '@/features/payroll/format';
import { financialYearLabel } from '../format';
import { useRefreshCompliance } from '../hooks/useCompliance';
import { rejectSchema, type RejectForm } from '../schemas/compliance.schema';
import { complianceService as svc } from '../services/compliance.service';
import { ELSEWHERE, RentCity, TaxRegime, type TaxDeclaration } from '../types';
import { DeclarationStatusBadge } from './declaration-status';
import { ProofChecks } from './tax-proofs';
import { ComplianceMessages } from '@/features/compliance/messages';

/** Shows a declaration; HR can verify it or send it back with a comment. */
export function ReviewDeclarationModal({ declaration, canReview, onOpenChange }: {
  declaration: TaxDeclaration | null; canReview: boolean; onOpenChange: (open: boolean) => void;
}) {
  const refresh = useRefreshCompliance();
  // Proof checks answer with the declaration as it now stands, so the modal follows them without reopening.
  const [current, setCurrent] = useState<TaxDeclaration | null>(declaration);
  useEffect(() => setCurrent(declaration), [declaration]);
  const d = current?.id === declaration?.id ? current : declaration;
  const [busy, setBusy] = useState<'verify' | 'reopen' | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<RejectForm>({ resolver: zodResolver(rejectSchema) });

  useEffect(() => {
    if (d) { reset({ comments: '' }); setFormError(null); }
  }, [d, reset]);

  if (!d) return null;
  const pending = canReview && d.status === 1;

  const verify = async () => {
    setBusy('verify');
    setFormError(null);
    try {
      await svc.verify(d.id, null);
      toast.success(ComplianceMessages.DeclarationVerified);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const reopen = async () => {
    setBusy('reopen');
    setFormError(null);
    try {
      setCurrent(await svc.reopen(d.id));
      toast.success(ComplianceMessages.DeclarationReopened, ComplianceMessages.EmployeeCanChangeIt);
      await refresh();
    } catch (e) {
      setFormError(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const reject = async (v: RejectForm) => {
    setFormError(null);
    try {
      await svc.reject(d.id, v.comments);
      toast.success(ComplianceMessages.DeclarationSentBack);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  return (
    <Modal open wide onOpenChange={onOpenChange} title={`${d.employeeName} · ${financialYearLabel(d.financialYearStart)}`}
      description={<span className="flex items-center gap-2">{d.employeeCode} <DeclarationStatusBadge status={d.status} /></span>}
      footer={pending ? <>
        <Button type="submit" form="reject-decl" variant="secondary" loading={isSubmitting}>Send back</Button>
        <Button onClick={verify} loading={busy === 'verify'}>Verify</Button>
      </> : <>
        {canReview && d.status === 2 && !d.proofsClosedAt && (
          <Button variant="secondary" onClick={reopen} loading={busy === 'reopen'}>Reopen for the employee</Button>
        )}
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Close</Button>
      </>}>
      <div className="space-y-4">
        {formError && <Alert tone="danger" title={formError} />}
        <DefinitionList items={[
          { label: 'Tax regime', value: TaxRegime[d.regime] },
          { label: 'Total declared', value: <span className="tabular-nums">{formatMoney(d.totalDeclared)}</span> },
          { label: 'Section 80C', value: <span className="tabular-nums">{formatMoney(d.section80C)}</span> },
          { label: 'Section 80D', value: <span className="tabular-nums">{formatMoney(d.section80D)}</span> },
          { label: 'Rent paid in the year', value: <span className="tabular-nums">{formatMoney(d.rentPaidAnnual)}</span> },
          ...(d.rentPaidAnnual > 0 ? [{ label: 'City rented in', value: d.rentCity ? RentCity[d.rentCity] : ELSEWHERE }] : []),
          { label: 'Home loan interest', value: <span className="tabular-nums">{formatMoney(d.homeLoanInterest)}</span> },
          { label: 'Other deductions', value: <span className="tabular-nums">{formatMoney(d.otherDeductions)}</span> },
          ...(d.previousEmployerIncome > 0 ? [
            { label: 'Salary from an earlier employer', value: <span className="tabular-nums">{formatMoney(d.previousEmployerIncome)}</span> },
            { label: 'Tax they deducted', value: <span className="tabular-nums">{formatMoney(d.previousEmployerTax)}</span> },
          ] : []),
        ]} />
        {d.reviewerComments && <Alert tone="info" title="Reviewer comment">{d.reviewerComments}</Alert>}
        <ProofChecks declaration={d} canReview={canReview} onChange={setCurrent} />
        {pending && (
          <form id="reject-decl" onSubmit={handleSubmit(reject)} noValidate>
            <Field label="Comment for the employee" htmlFor="rd-comments" error={errors.comments?.message} hint="Needed only when you send it back.">
              <Textarea id="rd-comments" rows={2} aria-invalid={!!errors.comments} {...register('comments')} />
            </Field>
          </form>
        )}
      </div>
    </Modal>
  );
}
