'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { employeesService } from '@/features/employees/services/employees.service';
import { localToday } from '@/lib/dates';
import { useRefreshShifts, useShiftOptions } from '../hooks/useShifts';
import { assignSchema, type AssignForm } from '../schemas/shift.schema';
import { shiftsService as svc } from '../services/shifts.service';
import { formatShiftTimes } from '../time';
import type { RosterRow } from '../types';
import { ShiftMessages } from '@/features/shifts/messages';

/** A select's uuid value, or null for the empty option. */
const optionalRef = { setValueAs: (v: string) => (v === '' || v == null ? null : v) };

/** Current employees (active, probation, on leave) of a department; up to 500. */
async function departmentEmployeeIds(departmentId: string): Promise<number[]> {
  const ids: number[] = [];
  for (let page = 1; page <= 5; page++) {
    const res = await employeesService.list({ pageNumber: page, pageSize: 100, departmentId });
    ids.push(...res.items.filter((e) => e.employmentStatus <= 3).map((e) => e.id));
    if (page * 100 >= res.totalCount) break;
  }
  return ids;
}

/** Give a shift to one employee or to everyone in a department from a date. */
export function AssignShiftModal({ open, onOpenChange }: { open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshShifts();
  const { data: shifts } = useShiftOptions();
  const { data: departments } = useLookup('departments');
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, watch, formState: { errors, isSubmitting } } = useForm<AssignForm>({ resolver: zodResolver(assignSchema) });
  const target = watch('target');

  useEffect(() => {
    if (open) {
      setFormError(null);
      reset({ shiftId: undefined as unknown as string, target: 'employee', employeeId: null, departmentId: null, effectiveFrom: localToday(), effectiveTo: '' });
    }
  }, [open, reset]);

  const onSubmit = async (v: AssignForm) => {
    setFormError(null);
    try {
      const to = v.effectiveTo || null;
      if (v.target === 'employee') {
        await svc.assign(v.employeeId!, v.shiftId, v.effectiveFrom, to);
        toast.success(ShiftMessages.ShiftAssigned);
      } else {
        const ids = await departmentEmployeeIds(v.departmentId!);
        if (!ids.length) {
          setFormError(ShiftMessages.ThisDepartmentHasNoCurrent);
          return;
        }
        await svc.assignMany(ids, v.shiftId, v.effectiveFrom, to);
        toast.success(ShiftMessages.ShiftAssignedTo(ids.length, ids.length === 1 ? 'employee' : 'employees'));
      }
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Assign shift"
      description="The new shift replaces the employee's current shift from the start date."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="assign-form" loading={isSubmitting}>Assign</Button></>}
    >
      <form id="assign-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{formError}</p>}
        <Field label="Shift" htmlFor="a-shift" error={errors.shiftId?.message} className="sm:col-span-2">
          <Select id="a-shift" aria-invalid={!!errors.shiftId} {...register('shiftId', optionalRef)}>
            <option value="">{shifts?.items.length === 0 ? 'Add a shift first' : 'Choose a shift'}</option>
            {shifts?.items.filter((s) => s.isActive).map((s) => <option key={s.id} value={s.id}>{s.name} · {formatShiftTimes(s)}</option>)}
          </Select>
        </Field>
        <fieldset className="sm:col-span-2">
          <legend className="mb-1.5 text-sm font-medium text-slate-700 dark:text-slate-300">Assign to</legend>
          <div className="flex gap-4 text-sm">
            <label className="flex items-center gap-2"><input type="radio" value="employee" {...register('target')} /> One employee</label>
            <label className="flex items-center gap-2"><input type="radio" value="department" {...register('target')} /> Everyone in a department</label>
          </div>
        </fieldset>
        {target === 'department' ? (
          <Field label="Department" htmlFor="a-dept" error={errors.departmentId?.message} className="sm:col-span-2">
            <Select id="a-dept" aria-invalid={!!errors.departmentId} {...register('departmentId', optionalRef)}>
              <option value="">Choose a department</option>
              {departments?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
            </Select>
          </Field>
        ) : (
          <Field label="Employee" htmlFor="a-emp" error={errors.employeeId?.message} className="sm:col-span-2">
            <Controller control={control} name="employeeId" render={({ field }) => <EmployeePicker id="a-emp" value={field.value} onChange={field.onChange} invalid={!!errors.employeeId} />} />
          </Field>
        )}
        <Field label="From" htmlFor="a-from" error={errors.effectiveFrom?.message}><Input id="a-from" type="date" aria-invalid={!!errors.effectiveFrom} {...register('effectiveFrom')} /></Field>
        <Field label="Until (optional)" htmlFor="a-to" error={errors.effectiveTo?.message} hint="Leave empty to keep it until changed.">
          <Input id="a-to" type="date" aria-invalid={!!errors.effectiveTo} {...register('effectiveTo')} />
        </Field>
      </form>
    </Modal>
  );
}

/** End an assignment on a chosen day. */
export function EndAssignmentModal({ row, onOpenChange }: { row: RosterRow | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshShifts();
  const [date, setDate] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!row) return;
    setError(null);
    const today = localToday();
    setDate(today < row.effectiveFrom ? row.effectiveFrom : row.effectiveTo && today > row.effectiveTo ? row.effectiveTo : today);
  }, [row]);

  const submit = async () => {
    if (!row) return;
    if (!date) return setError('Choose the last day.');
    if (date < row.effectiveFrom) return setError(`The assignment starts on ${formatDate(row.effectiveFrom)}.`);
    if (row.effectiveTo && date > row.effectiveTo) return setError(`The assignment already ends on ${formatDate(row.effectiveTo)}.`);
    setBusy(true);
    try {
      await svc.unassign(row.employeeId, date);
      toast.success(ShiftMessages.ShiftAssignmentEnded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal
      open={!!row}
      onOpenChange={onOpenChange}
      title={row ? `End ${row.shiftName} for ${row.employeeName}` : 'End assignment'}
      description="The employee works this shift up to and including the last day."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button onClick={submit} loading={busy}>End assignment</Button></>}
    >
      <Field label="Last day" htmlFor="end-date" error={error ?? undefined}>
        <Input id="end-date" type="date" value={date} min={row?.effectiveFrom} max={row?.effectiveTo ?? undefined} aria-invalid={!!error} onChange={(e) => setDate(e.target.value)} />
      </Field>
    </Modal>
  );
}
