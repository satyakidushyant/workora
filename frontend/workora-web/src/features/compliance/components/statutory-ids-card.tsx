'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Pencil } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshEmployees } from '@/features/employees/hooks/useEmployees';
import { useRefreshCompliance } from '../hooks/useCompliance';
import { statutoryIdsSchema, toStatutoryIds, type StatutoryIdsForm } from '../schemas/compliance.schema';
import { complianceService as svc } from '../services/compliance.service';
import { ComplianceMessages } from '@/features/compliance/messages';

interface Props {
  employeeId: string;
  pan: string | null;
  uan: string | null;
  esicNumber: string | null;
  canEdit: boolean;
}

const show = (v: string | null) => v ?? <span className="text-slate-400">Not added</span>;

/** PAN, UAN and ESIC number on the employee profile. Returns need them. */
export function StatutoryIdsCard({ employeeId, pan, uan, esicNumber, canEdit }: Props) {
  const [open, setOpen] = useState(false);
  return (
    <Card>
      <CardHeader
        title="Statutory numbers"
        description="Used for PF, ESI and TDS returns."
        actions={canEdit && <Button size="sm" variant="secondary" onClick={() => setOpen(true)}><Pencil className="h-4 w-4" /> Edit</Button>}
      />
      <CardBody>
        <DefinitionList items={[
          { label: 'PAN', value: pan ?? <span className="text-amber-700 dark:text-amber-400">Not added. Payroll deducts at least 20% tax without it.</span> },
          { label: 'UAN (PF)', value: show(uan) },
          { label: 'ESIC number', value: show(esicNumber) },
        ]} />
      </CardBody>
      <StatutoryIdsDialog open={open} onOpenChange={setOpen} employeeId={employeeId} current={{ pan, uan, esicNumber }} />
    </Card>
  );
}

function StatutoryIdsDialog({ open, onOpenChange, employeeId, current }: {
  open: boolean; onOpenChange: (v: boolean) => void; employeeId: string;
  current: { pan: string | null; uan: string | null; esicNumber: string | null };
}) {
  const refreshEmployees = useRefreshEmployees();
  const refreshCompliance = useRefreshCompliance();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<StatutoryIdsForm>({ resolver: zodResolver(statutoryIdsSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset({ pan: current.pan ?? '', uan: current.uan ?? '', esicNumber: current.esicNumber ?? '' });
  }, [open, current.pan, current.uan, current.esicNumber, reset]);

  const onSubmit = async (v: StatutoryIdsForm) => {
    setFormError(null);
    try {
      await svc.saveStatutoryIds(employeeId, toStatutoryIds(v));
      toast.success(ComplianceMessages.StatutoryNumbersSaved);
      await Promise.all([refreshEmployees(), refreshCompliance()]);
      onOpenChange(false);
    } catch (err) {
      setFormError(applyServerErrors(err, setError, ['pan', 'uan', 'esicNumber']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Statutory numbers" description="Leave a field empty if the employee does not have one."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="stat-ids" loading={isSubmitting}>Save</Button>
      </>}>
      <form id="stat-ids" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4">
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="PAN" htmlFor="si-pan" error={errors.pan?.message} hint="10 characters, like ABCDE1234F. Without it, payroll deducts at least 20% tax.">
          <Input id="si-pan" className="uppercase" autoComplete="off" aria-invalid={!!errors.pan} {...register('pan')} />
        </Field>
        <Field label="UAN" htmlFor="si-uan" error={errors.uan?.message} hint="12-digit universal account number for PF.">
          <Input id="si-uan" inputMode="numeric" autoComplete="off" aria-invalid={!!errors.uan} {...register('uan')} />
        </Field>
        <Field label="ESIC number" htmlFor="si-esic" error={errors.esicNumber?.message} hint="10-digit insurance number.">
          <Input id="si-esic" inputMode="numeric" autoComplete="off" aria-invalid={!!errors.esicNumber} {...register('esicNumber')} />
        </Field>
      </form>
    </Modal>
  );
}
