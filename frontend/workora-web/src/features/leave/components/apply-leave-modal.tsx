'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { localToday } from '@/lib/dates';
import { estimateDays, formatDays } from '../format';
import { useLeaveBalances, useLeaveTypes, useMyLeaveBalances, useRefreshLeave } from '../hooks/useLeave';
import { applyLeaveSchema, type ApplyLeaveForm } from '../schemas/leave.schema';
import { leaveService as svc } from '../services/leave.service';
import { LeaveMessages } from '@/features/leave/messages';

const fields = ['employeeId', 'leaveTypeId', 'startDate', 'endDate', 'halfDay', 'reason'] as const;
const optionalId = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };

/** Apply for leave: for yourself, or (HR) for another employee. */
export function ApplyLeaveModal({ open, onOpenChange, forSomeoneElse }: { open: boolean; onOpenChange: (v: boolean) => void; forSomeoneElse: boolean }) {
  const refresh = useRefreshLeave();
  const { data: types } = useLeaveTypes();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<ApplyLeaveForm>({
    resolver: zodResolver(applyLeaveSchema),
  });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    const today = localToday();
    reset({ employeeId: null, forSomeoneElse, leaveTypeId: undefined, startDate: today, endDate: today, halfDay: false, reason: '' });
  }, [open, forSomeoneElse, reset]);

  const [employeeId, leaveTypeId, startDate, endDate, halfDay] = watch(['employeeId', 'leaveTypeId', 'startDate', 'endDate', 'halfDay']);
  const day = /^\d{4}-\d{2}-\d{2}$/.test(startDate ?? '') ? startDate : null;
  const mine = useMyLeaveBalances(open && !forSomeoneElse ? day : null);
  const theirs = useLeaveBalances(open && forSomeoneElse && day ? employeeId : null, day ?? 0);
  const balances = forSomeoneElse ? theirs.data : mine.data;
  const type = types?.find((t) => t.id === leaveTypeId);
  const balance = balances?.find((b) => b.leaveTypeId === leaveTypeId);
  const estimate = estimateDays(startDate, endDate, halfDay);
  const short = !!balance && !!type && !type.allowNegativeBalance && estimate > balance.availableDays;
  const activeTypes = types?.filter((t) => t.isActive) ?? [];

  const onSubmit = async (v: ApplyLeaveForm) => {
    setFormError(null);
    try {
      const created = await svc.apply({
        leaveTypeId: v.leaveTypeId, startDate: v.startDate, endDate: v.endDate, halfDay: v.halfDay, reason: v.reason,
        employeeId: v.forSomeoneElse ? v.employeeId : null,
      });
      toast.success(LeaveMessages.LeaveRequestSent, LeaveMessages.RequestSummary(formatDays(created.daysCount), created.leaveTypeName ?? 'leave'));
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, fields);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={forSomeoneElse ? 'Apply for an employee' : 'Apply for leave'}
      description={forSomeoneElse ? 'The request goes through the normal approval steps.' : undefined}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="apply-leave-form" loading={isSubmitting}>Send request</Button></>}
    >
      <form id="apply-leave-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{formError}</p>}
        {forSomeoneElse && (
          <Field label="Employee" htmlFor="al-emp" error={errors.employeeId?.message} className="sm:col-span-2">
            <Controller control={control} name="employeeId" render={({ field }) => <EmployeePicker id="al-emp" value={field.value} onChange={field.onChange} invalid={!!errors.employeeId} />} />
          </Field>
        )}
        <Field
          label="Leave type"
          htmlFor="al-type"
          error={errors.leaveTypeId?.message}
          className="sm:col-span-2"
          hint={balance ? `${formatDays(balance.availableDays)} left in ${balance.yearName || balance.year}.` : undefined}
        >
          <Select id="al-type" aria-invalid={!!errors.leaveTypeId} {...register('leaveTypeId', optionalId)}>
            <option value="">{types ? (activeTypes.length ? 'Choose a leave type' : 'No leave types set up') : 'Loading…'}</option>
            {activeTypes.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
          </Select>
        </Field>
        <Field label="From" htmlFor="al-from" error={errors.startDate?.message}><Input id="al-from" type="date" aria-invalid={!!errors.startDate} {...register('startDate')} /></Field>
        <Field label="To" htmlFor="al-to" error={errors.endDate?.message}><Input id="al-to" type="date" aria-invalid={!!errors.endDate} {...register('endDate')} /></Field>
        <div className="sm:col-span-2">
          <Checkbox id="al-half" label="Half day" disabled={startDate !== endDate} {...register('halfDay')} />
          {errors.halfDay?.message && <p className="mt-1 text-xs text-red-600">{errors.halfDay.message}</p>}
        </div>
        <p className="text-sm text-slate-600 sm:col-span-2 dark:text-slate-400" aria-live="polite">
          {estimate > 0 && <>Up to <span className="font-medium text-slate-900 dark:text-slate-100">{formatDays(estimate)}</span>. Weekly offs and company holidays are not counted.</>}
          {short && <span className="mt-1 block text-red-600">This is more than the {formatDays(balance.availableDays)} left.</span>}
        </p>
        <Field label="Reason" htmlFor="al-reason" error={errors.reason?.message} className="sm:col-span-2"><Textarea id="al-reason" rows={3} {...register('reason')} /></Field>
      </form>
    </Modal>
  );
}
