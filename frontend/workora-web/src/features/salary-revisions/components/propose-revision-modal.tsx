'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { formatMoney } from '@/features/payroll/format';
import { localToday } from '@/lib/dates';
import { defaultEffectiveFrom, previewSalary, reachesPaidMonths } from '../format';
import { useRefreshSalaryRevisions, useSalaryRevisionOptions } from '../hooks/useSalaryRevisions';
import { SalaryRevisionMessages as Msg } from '../messages';
import { proposeRevisionSchema, type ProposeRevisionForm } from '../schemas/salary-revision.schema';
import { salaryRevisionsService as svc } from '../services/salary-revisions.service';

const fields = ['employeeId', 'kind', 'value', 'effectiveFrom', 'reason', 'newStructureId'] as const;

/** Proposes a change to someone's monthly basic: the people offered are the ones the caller may propose for. */
export function ProposeRevisionModal({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshSalaryRevisions();
  const { data: options, isLoading } = useSalaryRevisionOptions(open);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, watch, setError, formState: { errors, isSubmitting } } =
    useForm<ProposeRevisionForm>({ resolver: zodResolver(proposeRevisionSchema) });
  const today = localToday();

  useEffect(() => {
    if (open && options) {
      reset({ employeeId: 0, kind: 1, value: 10, effectiveFrom: defaultEffectiveFrom(today, options.earliestDate), reason: '', newStructureId: null });
      setFormError(null);
    }
  }, [open, options, reset, today]);

  const employeeId = Number(watch('employeeId'));
  const kind = Number(watch('kind')) as 1 | 2;
  const value = Number(watch('value'));
  const person = options?.employees.find((e) => e.employeeId === employeeId);
  const preview = person?.currentSalary != null && Number.isFinite(value) ? previewSalary(person.currentSalary, kind, value) : null;
  const backdated = reachesPaidMonths(watch('effectiveFrom'), options?.arrearsBefore ?? null);

  const onSubmit = async (v: ProposeRevisionForm) => {
    setFormError(null);
    try {
      await svc.propose({ ...v, newStructureId: v.newStructureId ?? null });
      toast.success(Msg.Proposed);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  const numberOrNull = (v: unknown) => (v === '' || v == null ? null : Number(v));

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.ProposeTitle} description={Msg.ProposeDescription}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button type="submit" form="propose-revision" loading={isSubmitting} disabled={!options || options.employees.length === 0}>{Msg.Send}</Button>
      </>}>
      {isLoading || !options ? <div className="space-y-3">{[0, 1, 2].map((i) => <Skeleton key={i} className="h-10 w-full" />)}</div>
        : options.employees.length === 0 ? <p className="text-sm text-slate-600 dark:text-slate-400">{Msg.NothingToPropose}</p>
        : (
          <form id="propose-revision" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
            {formError && <Alert tone="danger" title={formError} />}
            <Field label={Msg.Employee} htmlFor="sr-employee" error={errors.employeeId?.message}
              hint={person ? `${Msg.Current}: ${person.currentSalary != null ? `₹${formatMoney(person.currentSalary)} · ${person.structureName}` : Msg.NoSalary}` : undefined}>
              <Select id="sr-employee" aria-invalid={!!errors.employeeId} {...register('employeeId', { valueAsNumber: true })}>
                <option value={0}>{Msg.ChooseEmployee}</option>
                {options.employees.map((e) => (
                  <option key={e.employeeId} value={e.employeeId} disabled={e.hasOpenRevision}>
                    {e.name} ({e.employeeCode}){e.hasOpenRevision ? ` · ${Msg.OpenAlready}` : ''}
                  </option>
                ))}
              </Select>
            </Field>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={Msg.Kind} htmlFor="sr-kind">
                <Select id="sr-kind" {...register('kind', { valueAsNumber: true })}>
                  <option value={1}>{Msg.Percentage}</option>
                  <option value={2}>{Msg.Amount}</option>
                </Select>
              </Field>
              <Field label={kind === 1 ? `${Msg.Value} (%)` : `${Msg.Value} (₹)`} htmlFor="sr-value" error={errors.value?.message}
                hint={kind === 1 ? Msg.ValueHintPercent : Msg.ValueHintAmount}>
                <Input id="sr-value" type="number" step={kind === 1 ? 0.5 : 100} aria-invalid={!!errors.value} {...register('value', { valueAsNumber: true })} />
              </Field>
            </div>
            {preview !== null && (
              <p className="text-sm text-slate-600 dark:text-slate-400">
                {Msg.NewSalary}: <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">₹{formatMoney(preview)}</span>
              </p>
            )}
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={Msg.From} htmlFor="sr-from" error={errors.effectiveFrom?.message}
                hint={options.lastPaidMonth ? (backdated ? Msg.ArrearsHint(options.lastPaidMonth) : Msg.FromHint(options.lastPaidMonth)) : undefined}>
                <Input id="sr-from" type="date" min={options.earliestDate ?? undefined} aria-invalid={!!errors.effectiveFrom} {...register('effectiveFrom')} />
              </Field>
              <Field label={Msg.Structure} htmlFor="sr-structure" error={errors.newStructureId?.message}>
                <Select id="sr-structure" {...register('newStructureId', { setValueAs: numberOrNull })}>
                  <option value="">{Msg.KeepStructure}</option>
                  {options.structures.filter((s) => s.id !== person?.structureId).map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
                </Select>
              </Field>
            </div>
            <Field label={Msg.Reason} htmlFor="sr-reason" error={errors.reason?.message}>
              <Textarea id="sr-reason" rows={2} aria-invalid={!!errors.reason} {...register('reason')} />
            </Field>
          </form>
        )}
    </Modal>
  );
}
