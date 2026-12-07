'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Plus, Trash2 } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useEffect, useState } from 'react';
import { useFieldArray, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { formatMoney, lockedRuns, offCycleTotals, periodLabel } from '../format';
import { usePayrollRun, usePayrollRuns, useRefreshPayroll } from '../hooks/usePayroll';
import { offCycleSchema, type OffCycleForm } from '../schemas/payroll.schema';
import { payrollService as svc } from '../services/payroll.service';
import { PayrollMessages } from '@/features/payroll/messages';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
const blank = { employeeId: 0, name: '', type: 1 as const, amount: Number.NaN };

/** Corrects an approved or paid month: amounts paid to or recovered from employees, as a separate run (FR-28.6). */
export function OffCycleModal({ open, onOpenChange }: { open: boolean; onOpenChange: (v: boolean) => void }) {
  const router = useRouter();
  const refresh = useRefreshPayroll();
  const { data: runs } = usePayrollRuns({ pageNumber: 1, pageSize: 100 });
  const months = lockedRuns(runs?.items ?? []);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } =
    useForm<OffCycleForm>({ resolver: zodResolver(offCycleSchema) });
  const { fields, append, remove } = useFieldArray({ control, name: 'lines' });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset({ runId: Number.NaN, reason: '', lines: [{ ...blank }] });
  }, [open, reset]);

  const runId = Number(watch('runId'));
  const { data: run } = usePayrollRun(open ? runId : 0);
  const people = (run?.payslips ?? []).map((p) => ({ id: p.employeeId, label: `${p.employeeName} · ${p.employeeCode}` }));
  const totals = offCycleTotals((watch('lines') ?? []).map((l) => ({ employeeId: Number(l.employeeId), type: Number(l.type) as 1 | 2, amount: Number(l.amount) })));

  const onSubmit = async (v: OffCycleForm) => {
    setFormError(null);
    const month = months.find((m) => m.id === v.runId);
    if (!month) { setError('runId', { message: PayrollMessages.ChooseLockedMonth }); return; }
    try {
      const created = await svc.createOffCycle({ periodMonth: month.periodMonth, periodYear: month.periodYear, reason: v.reason.trim(), lines: v.lines });
      toast.success(PayrollMessages.OffCycleAdded(periodLabel(month.periodMonth, month.periodYear)));
      await refresh();
      onOpenChange(false);
      router.push(`/app/payroll/runs/${created.id}`);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['reason']);
      if (ApiError.from(e).fieldErrors.some((f) => /^period/i.test(f.field ?? ''))) setError('runId', { message: ApiError.from(e).fieldErrors[0]!.message });
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  const cell = 'px-1 py-1.5 align-top';
  return (
    <Modal
      wide
      open={open}
      onOpenChange={onOpenChange}
      title="Off-cycle run"
      description="Corrects a month already approved or paid without changing it: arrears or missed amounts paid, or excess pay recovered, on separate payslips."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="off-cycle-form" loading={isSubmitting}>Add off-cycle run</Button></>}
    >
      <form id="off-cycle-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Month corrected" htmlFor="oc-month" error={errors.runId?.message} hint={months.length === 0 ? 'Approve a month\'s payroll first.' : undefined}>
            <Select id="oc-month" aria-invalid={!!errors.runId} {...register('runId', { valueAsNumber: true })}>
              <option value="">Choose a month</option>
              {months.map((m) => <option key={m.id} value={m.id}>{periodLabel(m.periodMonth, m.periodYear)}{m.status === 4 ? ' (paid)' : ''}</option>)}
            </Select>
          </Field>
          <Field label="Reason" htmlFor="oc-reason" error={errors.reason?.message}>
            <Textarea id="oc-reason" rows={1} placeholder="Arrears of the March increment" aria-invalid={!!errors.reason} {...register('reason')} />
          </Field>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full min-w-[640px] text-sm">
            <thead>
              <tr className="text-left text-xs font-medium text-slate-500">
                <th className="px-1 pb-1">Employee</th><th className="px-1 pb-1">What it is</th><th className="w-36 px-1 pb-1">Kind</th>
                <th className="w-32 px-1 pb-1">Amount</th><th className="w-10" />
              </tr>
            </thead>
            <tbody>
              {fields.map((f, i) => {
                const e = errors.lines?.[i];
                return (
                  <tr key={f.id}>
                    <td className={cell}>
                      <Select aria-label={`Employee of adjustment ${i + 1}`} aria-invalid={!!e?.employeeId} disabled={!run} {...register(`lines.${i}.employeeId`, { valueAsNumber: true })}>
                        <option value="">{run ? 'Choose' : 'Choose the month first'}</option>
                        {people.map((p) => <option key={p.id} value={p.id}>{p.label}</option>)}
                      </Select>
                      {e?.employeeId && <p className="mt-1 text-xs text-red-600">{e.employeeId.message}</p>}
                    </td>
                    <td className={cell}>
                      <Input aria-label={`What adjustment ${i + 1} is`} placeholder="Arrears" aria-invalid={!!e?.name} {...register(`lines.${i}.name`)} />
                      {e?.name && <p className="mt-1 text-xs text-red-600">{e.name.message}</p>}
                    </td>
                    <td className={cell}>
                      <Select aria-label={`Kind of adjustment ${i + 1}`} {...register(`lines.${i}.type`, { valueAsNumber: true })}>
                        <option value={1}>Paid (earning)</option>
                        <option value={2}>Recovered (deduction)</option>
                      </Select>
                    </td>
                    <td className={cell}>
                      <Input aria-label={`Amount of adjustment ${i + 1}`} type="number" min={0} step="0.01" aria-invalid={!!e?.amount} {...register(`lines.${i}.amount`, num)} />
                      {e?.amount && <p className="mt-1 text-xs text-red-600">{e.amount.message}</p>}
                    </td>
                    <td className={cell}>
                      <Button type="button" size="icon" variant="ghost" aria-label={`Remove adjustment ${i + 1}`} disabled={fields.length === 1} onClick={() => remove(i)}><Trash2 className="h-4 w-4" /></Button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
        {errors.lines?.message && <p className="text-xs text-red-600">{errors.lines.message}</p>}
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Button type="button" variant="secondary" size="sm" onClick={() => append({ ...blank })}><Plus className="h-4 w-4" /> Add adjustment</Button>
          <p className="text-sm text-slate-600 dark:text-slate-300">
            {totals.employees} {totals.employees === 1 ? 'employee' : 'employees'} · paid <span className="tabular-nums">{formatMoney(totals.paid)}</span> · recovered{' '}
            <span className="tabular-nums">{formatMoney(totals.recovered)}</span> · net <span className="font-medium tabular-nums">{formatMoney(totals.net)}</span>
          </p>
        </div>
      </form>
    </Modal>
  );
}
