'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { formatCheckOut, formatTime, toInstant, toTimeInput } from '@/features/attendance/format';
import type { AttendanceRecord } from '@/features/attendance/types';
import { useRefreshMine } from '../hooks/useMy';
import { correctionSchema, type CorrectionForm } from '../schemas/my.schema';
import { myService } from '../services/my.service';
import { SelfServiceMessages } from '@/features/my/messages';

/** Ask HR to fix the times of one of your own days. */
export function CorrectionModal({ record, onOpenChange }: { record: AttendanceRecord | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshMine();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<CorrectionForm>({ resolver: zodResolver(correctionSchema) });

  useEffect(() => {
    if (!record) return;
    setFormError(null);
    const outNextDay = !!record.checkOutTime && formatCheckOut(record.checkOutTime, record.attendanceDate).endsWith('+1');
    reset({ checkIn: toTimeInput(record.checkInTime), checkOut: toTimeInput(record.checkOutTime), outNextDay, reason: '' });
  }, [record, reset]);

  if (!record) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const day = record.attendanceDate;

  const onSubmit = async (v: CorrectionForm) => {
    setFormError(null);
    try {
      await myService.requestCorrection(record.id, {
        requestedCheckInTime: v.checkIn ? toInstant(day, v.checkIn) : null,
        requestedCheckOutTime: v.checkOut ? toInstant(day, v.checkOut, v.outNextDay) : null,
        reason: v.reason,
      });
      toast.success(SelfServiceMessages.CorrectionSent, SelfServiceMessages.HRWillReviewIt);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={`Fix ${formatDate(day, 'EEE dd MMM yyyy')}`}
      description={`Recorded: ${formatTime(record.checkInTime)} – ${formatCheckOut(record.checkOutTime, day)}. Enter the right times.`}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="correction-form" loading={isSubmitting}>Send to HR</Button></>}
    >
      <form id="correction-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-3">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-3">{formError}</p>}
        <Field label="Check-in" htmlFor="c-in" error={errors.checkIn?.message}><Input id="c-in" type="time" aria-invalid={!!errors.checkIn} {...register('checkIn')} /></Field>
        <Field label="Check-out" htmlFor="c-out" error={errors.checkOut?.message}><Input id="c-out" type="time" aria-invalid={!!errors.checkOut} {...register('checkOut')} /></Field>
        <div className="flex items-end pb-2"><Checkbox id="c-next" label="Next day" {...register('outNextDay')} /></div>
        <Field label="Reason" htmlFor="c-reason" error={errors.reason?.message} className="sm:col-span-3">
          <Textarea id="c-reason" rows={2} placeholder="For example: the card reader was down" {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}
