'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshHolidays } from '../hooks/useHolidays';
import { HolidayMessages as Msg, HolidayTypeLabels } from '../messages';
import { holidaySchema, type HolidayForm } from '../schemas/holiday.schema';
import { holidaysService as svc } from '../services/holidays.service';
import { HolidayType, type Holiday, type HolidayTypeCode } from '../types';
import { BranchSelect } from './branch-select';

export type HolidayTarget = { holiday: Holiday } | { date: string; branchId: string | null };

/** Add a holiday, or change one. */
export function HolidayModal({ target, onOpenChange }: { target: HolidayTarget | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshHolidays();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<HolidayForm>({ resolver: zodResolver(holidaySchema) });
  useEffect(() => {
    if (!target) return;
    setFormError(null);
    reset('holiday' in target
      ? { name: target.holiday.name, date: target.holiday.date, type: target.holiday.type, branchId: target.holiday.branchId, description: target.holiday.description ?? '' }
      : { name: '', date: target.date, type: HolidayType.Public, branchId: target.branchId, description: '' });
  }, [target, reset]);
  if (!target) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const editing = 'holiday' in target ? target.holiday : null;

  const onSubmit = async (v: HolidayForm) => {
    setFormError(null);
    const body = { name: v.name, date: v.date, type: v.type as HolidayTypeCode, branchId: v.branchId, description: v.description || null };
    try {
      if (editing) await svc.update(editing.id, body);
      else await svc.create(body);
      toast.success(editing ? Msg.Saved : Msg.Added);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['name', 'date', 'type', 'branchId', 'description']);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={editing ? Msg.EditTitle : Msg.AddTitle}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button type="submit" form="holiday-form" loading={isSubmitting}>{Msg.Save}</Button></>}
    >
      <form id="holiday-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label={Msg.Name} htmlFor="hol-name" error={errors.name?.message}>
          <Input id="hol-name" maxLength={150} aria-invalid={!!errors.name} {...register('name')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label={Msg.Date} htmlFor="hol-date" error={errors.date?.message}>
            <Input id="hol-date" type="date" aria-invalid={!!errors.date} {...register('date')} />
          </Field>
          <Field label={Msg.Kind} htmlFor="hol-type" error={errors.type?.message}>
            <Select id="hol-type" {...register('type', { valueAsNumber: true })}>
              {Object.entries(HolidayTypeLabels).map(([code, label]) => <option key={code} value={code}>{label}</option>)}
            </Select>
          </Field>
        </div>
        <Field label={Msg.ForWhom} htmlFor="hol-branch" error={errors.branchId?.message}>
          <Controller control={control} name="branchId" render={({ field }) => (
            <BranchSelect id="hol-branch" value={field.value ?? null} onChange={field.onChange} allLabel={Msg.WholeCompany} />
          )} />
        </Field>
        <Field label={Msg.Note} htmlFor="hol-note" error={errors.description?.message}>
          <Textarea id="hol-note" rows={2} maxLength={500} {...register('description')} />
        </Field>
      </form>
    </Modal>
  );
}
