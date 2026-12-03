'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Pencil } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import Link from 'next/link';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { localToday, monthRange, shiftDate } from '@/lib/dates';
import { currentSalary, estimatePay, formatMoney } from '../format';
import { useRefreshPayroll, useSalaryHistory, useSalaryStructures } from '../hooks/usePayroll';
import { salarySchema, type SalaryForm } from '../schemas/payroll.schema';
import { payrollService as svc } from '../services/payroll.service';
import type { SalaryAssignment } from '../types';
import { PayrollMessages } from '@/features/payroll/messages';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };

function SalaryModal({ open, onOpenChange, employeeId, hireDate, current }: {
  open: boolean; onOpenChange: (v: boolean) => void; employeeId: number; hireDate: string; current: SalaryAssignment | null;
}) {
  const refresh = useRefreshPayroll();
  const { data: structures } = useSalaryStructures(open);
  const structuresLoaded = !!structures;
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<SalaryForm>({ resolver: zodResolver(salarySchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    const today = localToday();
    const firstOfMonth = `${today.slice(0, 8)}01`;
    const nextMonth = shiftDate(monthRange(today.slice(0, 7)).end, 1);
    reset({
      salaryStructureId: current?.salaryStructureId ?? (undefined as unknown as number),
      baseSalary: current?.baseSalary ?? (undefined as unknown as number),
      // A change usually starts with the next month; a first salary from the joining date or this month.
      effectiveFrom: current ? (nextMonth > current.effectiveFrom ? nextMonth : shiftDate(current.effectiveFrom, 1)) : (hireDate > firstOfMonth ? hireDate : firstOfMonth),
    });
    // Reset again once the structures arrive, so the select can show the current one.
  }, [open, current, hireDate, reset, structuresLoaded]);

  const [structureId, basic] = watch(['salaryStructureId', 'baseSalary']);
  const structure = structures?.find((s) => s.id === structureId);
  const preview = structure && Number.isFinite(basic) && basic > 0 ? estimatePay(basic, structure.components) : null;

  const onSubmit = async (v: SalaryForm) => {
    setFormError(null);
    try {
      await svc.assignSalary({ employeeId, ...v, effectiveTo: null });
      toast.success(PayrollMessages.SalarySaved);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['salaryStructureId', 'baseSalary', 'effectiveFrom']);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={current ? 'Change salary' : 'Set salary'}
      description={`${current ? 'The current salary ends the day before the new one starts. ' : ''}A month is paid at the salary in force on its last day (or the last day worked).`}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="salary-form" loading={isSubmitting} disabled={structures?.length === 0}>Save</Button></>}
    >
      <form id="salary-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{formError}</p>}
        {structures?.length === 0 && (
          <p className="text-sm text-amber-700 sm:col-span-2">There are no salary structures yet. <Link href="/app/payroll/structures" className="font-medium underline">Add one first</Link>.</p>
        )}
        <Field label="Salary structure" htmlFor="sal-structure" error={errors.salaryStructureId?.message} className="sm:col-span-2">
          <Select id="sal-structure" aria-invalid={!!errors.salaryStructureId} {...register('salaryStructureId', { valueAsNumber: true })}>
            <option value="">Choose…</option>
            {structures?.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
          </Select>
        </Field>
        <Field label="Monthly basic" htmlFor="sal-basic" error={errors.baseSalary?.message}>
          <Input id="sal-basic" type="number" min={0} step="0.01" aria-invalid={!!errors.baseSalary} {...register('baseSalary', num)} />
        </Field>
        <Field label="Starts on" htmlFor="sal-from" error={errors.effectiveFrom?.message}>
          <Input id="sal-from" type="date" min={hireDate} aria-invalid={!!errors.effectiveFrom} {...register('effectiveFrom')} />
        </Field>
        {preview && (
          <p className="text-sm text-slate-500 sm:col-span-2">
            A full month: gross {formatMoney(preview.gross)}, deductions {formatMoney(preview.deductions)},{' '}
            <span className="font-medium text-slate-700 dark:text-slate-200">net {formatMoney(preview.net)}</span>
          </p>
        )}
      </form>
    </Modal>
  );
}

/** Salary section of the employee profile: the current salary, its history and a way to change it. */
export function SalaryCard({ employeeId, hireDate, canChange }: { employeeId: number; hireDate: string; canChange: boolean }) {
  const { data: history, error } = useSalaryHistory(employeeId);
  const canManage = useHasPermission(Permissions.PayrollManage);
  const [open, setOpen] = useState(false);
  const today = localToday();
  const current = history ? currentSalary(history, today) : null;

  return (
    <Card>
      <CardHeader
        title="Salary"
        actions={canManage && canChange && history && (
          <Button size="sm" variant="secondary" onClick={() => setOpen(true)}><Pencil className="h-4 w-4" /> {current ? 'Change' : 'Set salary'}</Button>
        )}
      />
      <CardBody>
        {error ? <p className="text-sm text-red-600">{error.message}</p> : !history ? <Skeleton className="h-10" /> : history.length === 0 ? (
          <p className="text-sm text-slate-500">No salary assigned, so this person is left out of payroll.</p>
        ) : (
          <ul className="space-y-3 text-sm">
            {history.map((a) => (
              <li key={a.id} className="flex items-start justify-between gap-3">
                <div>
                  <p className="font-medium text-slate-900 dark:text-slate-100">
                    {formatMoney(a.baseSalary)} <span className="font-normal text-slate-500">basic · {a.salaryStructureName}</span>
                  </p>
                  <p className="text-slate-500">{formatDate(a.effectiveFrom)} – {a.effectiveTo ? formatDate(a.effectiveTo) : 'now'}</p>
                </div>
                {a === current && <Badge tone={a.effectiveFrom > today ? 'info' : 'success'}>{a.effectiveFrom > today ? 'Upcoming' : 'Current'}</Badge>}
              </li>
            ))}
          </ul>
        )}
      </CardBody>
      <SalaryModal open={open} onOpenChange={setOpen} employeeId={employeeId} hireDate={hireDate} current={current} />
    </Card>
  );
}
