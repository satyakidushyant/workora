'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { parseISO, format } from 'date-fns';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { toInstant, toTimeInput } from '../format';
import { useRefreshAttendance } from '../hooks/useAttendance';
import { markSchema, type MarkForm } from '../schemas/attendance.schema';
import { attendanceService as svc } from '../services/attendance.service';
import { AttendanceStatus, WorkedStatuses, type AttendanceStatusCode } from '../types';
import { AttendanceMessages } from '@/features/attendance/messages';

export interface MarkTarget {
  employeeId: number;
  employeeName: string;
  date: string;
  status: AttendanceStatusCode | null;
  checkInTime: string | null;
  checkOutTime: string | null;
  remarks: string | null;
}

const fields = ['status', 'checkInTime', 'checkOutTime', 'remarks'] as const;
const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };

/** HR entry of one employee's attendance for one day. Saving replaces what was recorded. */
export function MarkAttendanceModal({ target, onOpenChange }: { target: MarkTarget | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshAttendance();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<MarkForm>({ resolver: zodResolver(markSchema) });
  const status = watch('status') as AttendanceStatusCode | undefined;
  const worked = status != null && WorkedStatuses.includes(status);

  useEffect(() => {
    if (!target) return;
    setFormError(null);
    const outDay = target.checkOutTime ? format(parseISO(target.checkOutTime), 'yyyy-MM-dd') : null;
    reset({
      status: target.status ?? 1,
      checkInTime: toTimeInput(target.checkInTime),
      checkOutTime: toTimeInput(target.checkOutTime),
      outNextDay: !!outDay && outDay > target.date,
      remarks: target.remarks ?? '',
    });
  }, [target, reset]);

  const onSubmit = async (v: MarkForm) => {
    if (!target) return;
    setFormError(null);
    const isWorked = WorkedStatuses.includes(v.status as AttendanceStatusCode);
    try {
      await svc.mark({
        employeeId: target.employeeId,
        date: target.date,
        status: v.status as AttendanceStatusCode,
        checkInTime: isWorked && v.checkInTime ? toInstant(target.date, v.checkInTime) : null,
        checkOutTime: isWorked && v.checkOutTime ? toInstant(target.date, v.checkOutTime, v.outNextDay) : null,
        remarks: v.remarks || null,
      });
      toast.success(AttendanceMessages.AttendanceSaved);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, fields);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open={!!target}
      onOpenChange={onOpenChange}
      title={target ? `${target.employeeName}, ${formatDate(target.date, 'EEE dd MMM yyyy')}` : 'Mark attendance'}
      description={target?.status != null ? 'Saving replaces the recorded attendance for this day.' : 'Nothing is recorded for this day yet.'}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="mark-form" loading={isSubmitting}>Save</Button></>}
    >
      <form id="mark-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{formError}</p>}
        <Field label="Status" htmlFor="m-status" error={errors.status?.message} className="sm:col-span-2">
          <Select id="m-status" aria-invalid={!!errors.status} {...register('status', num)}>
            {Object.entries(AttendanceStatus).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </Select>
        </Field>
        {worked ? (
          <>
            <Field label="Check-in" htmlFor="m-in" error={errors.checkInTime?.message}><Input id="m-in" type="time" aria-invalid={!!errors.checkInTime} {...register('checkInTime')} /></Field>
            <Field label="Check-out (optional)" htmlFor="m-out" error={errors.checkOutTime?.message}><Input id="m-out" type="time" aria-invalid={!!errors.checkOutTime} {...register('checkOutTime')} /></Field>
            <div className="sm:col-span-2"><Checkbox id="m-next" label="Checked out the next day" hint="For night shifts." {...register('outNextDay')} /></div>
          </>
        ) : (
          <p className="text-sm text-slate-500 sm:col-span-2">No check-in or check-out times are kept for this status.</p>
        )}
        <Field label="Remarks" htmlFor="m-remarks" error={errors.remarks?.message} className="sm:col-span-2"><Textarea id="m-remarks" rows={2} placeholder="Why this was entered by hand" {...register('remarks')} /></Field>
      </form>
    </Modal>
  );
}
