'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useActiveCompanyRecord } from '@/features/company-setup/hooks/useCompanySetup';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { useRefreshShifts } from '../hooks/useShifts';
import { shiftSchema, type ShiftForm } from '../schemas/shift.schema';
import { shiftsService as svc } from '../services/shifts.service';
import { formatMinutes, shiftMinutes, toApiTime, toInputTime } from '../time';
import type { Shift } from '../types';
import { ShiftMessages } from '@/features/shifts/messages';

const fields = ['name', 'code', 'startTime', 'endTime', 'spansMidnight', 'gracePeriodMinutes', 'breakMinutes', 'halfDayHours', 'fullDayHours', 'branchId', 'description'] as const;
const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
const optionalHours = { setValueAs: (v: string) => (v === '' || v == null ? null : Number(v)) };
/** The branch select's uuid, or null for every branch. */
const optionalRef = { setValueAs: (v: string) => (v === '' || v == null ? null : v) };

export function ShiftModal({ open, onOpenChange, editing }: { open: boolean; onOpenChange: (v: boolean) => void; editing: Shift | null }) {
  const refresh = useRefreshShifts();
  const { data: company } = useActiveCompanyRecord();
  const { data: branches } = useLookup('branches');
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<ShiftForm>({ resolver: zodResolver(shiftSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? {
          name: editing.name, code: editing.code, startTime: toInputTime(editing.startTime), endTime: toInputTime(editing.endTime),
          spansMidnight: editing.spansMidnight, gracePeriodMinutes: editing.gracePeriodMinutes, breakMinutes: editing.breakMinutes,
          halfDayHours: editing.halfDayHours, fullDayHours: editing.fullDayHours, branchId: editing.branchId, description: editing.description ?? '',
        }
      : { name: '', code: '', startTime: '09:00', endTime: '18:00', spansMidnight: false, gracePeriodMinutes: 15, breakMinutes: 60, halfDayHours: null, fullDayHours: null, branchId: null, description: '' });
  }, [open, editing, reset]);

  const [start, end, spans, brk] = watch(['startTime', 'endTime', 'spansMidnight', 'breakMinutes']);
  const length = start && end && start !== end ? shiftMinutes(start, end, !!spans) : 0;
  const work = length > 0 ? length - (Number.isFinite(brk) ? brk : 0) : 0;

  const onSubmit = async (v: ShiftForm) => {
    setFormError(null);
    try {
      const input = {
        ...v, code: v.code.toUpperCase(), startTime: toApiTime(v.startTime), endTime: toApiTime(v.endTime), description: v.description || null,
      };
      if (editing) await svc.update(editing.id, input);
      else if (company) await svc.create(company.id, input);
      else throw new Error('The active company could not be loaded.');
      toast.success(editing ? ShiftMessages.ShiftUpdated : ShiftMessages.ShiftAdded);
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
      title={editing ? `Edit ${editing.name}` : 'Add shift'}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="shift-form" loading={isSubmitting}>{editing ? 'Save' : 'Add shift'}</Button></>}
    >
      <form id="shift-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-3">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-3">{formError}</p>}
        <Field label="Name" htmlFor="s-name" error={errors.name?.message} className="sm:col-span-2"><Input id="s-name" placeholder="General shift" aria-invalid={!!errors.name} {...register('name')} /></Field>
        <Field label="Code" htmlFor="s-code" error={errors.code?.message}><Input id="s-code" className="uppercase" placeholder="GEN" aria-invalid={!!errors.code} {...register('code')} /></Field>
        <Field label="Starts" htmlFor="s-start" error={errors.startTime?.message}><Input id="s-start" type="time" aria-invalid={!!errors.startTime} {...register('startTime')} /></Field>
        <Field label="Ends" htmlFor="s-end" error={errors.endTime?.message}><Input id="s-end" type="time" aria-invalid={!!errors.endTime} {...register('endTime')} /></Field>
        <div className="flex items-end pb-2"><Checkbox id="s-night" label="Ends the next day" {...register('spansMidnight')} /></div>
        <Field label="Grace period (min)" htmlFor="s-grace" error={errors.gracePeriodMinutes?.message} hint="Check-ins within this time are not late.">
          <Input id="s-grace" type="number" min={0} max={240} aria-invalid={!!errors.gracePeriodMinutes} {...register('gracePeriodMinutes', num)} />
        </Field>
        <Field label="Break (min)" htmlFor="s-break" error={errors.breakMinutes?.message}>
          <Input id="s-break" type="number" min={0} max={480} aria-invalid={!!errors.breakMinutes} {...register('breakMinutes', num)} />
        </Field>
        <div className="flex items-end pb-2 text-sm text-slate-600 dark:text-slate-400" aria-live="polite">
          {work > 0 ? <>Working time: <span className="ml-1 font-medium text-slate-900 dark:text-slate-100">{formatMinutes(work)}</span></> : null}
        </div>
        <Field label="Full day (hours)" htmlFor="s-full" error={errors.fullDayHours?.message} className="sm:col-span-3 sm:col-start-1"
          hint="Optional. Fewer hours between check-in and check-out make the day a half day.">
          <Input id="s-full" type="number" min={0.25} step={0.25} className="w-32" placeholder="e.g. 8" aria-invalid={!!errors.fullDayHours} {...register('fullDayHours', optionalHours)} />
        </Field>
        <Field label="Half day (hours)" htmlFor="s-half" error={errors.halfDayHours?.message} className="sm:col-span-3"
          hint="Optional. Fewer hours make the day absent. Days without a check-out are not changed.">
          <Input id="s-half" type="number" min={0.25} step={0.25} className="w-32" placeholder="e.g. 4" aria-invalid={!!errors.halfDayHours} {...register('halfDayHours', optionalHours)} />
        </Field>
        <Field label="Branch" htmlFor="s-branch" error={errors.branchId?.message} className="sm:col-span-3" hint="Leave as all branches unless the shift is only used at one office.">
          <Select id="s-branch" {...register('branchId', optionalRef)}>
            <option value="">All branches</option>
            {branches?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </Select>
        </Field>
        <Field label="Description" htmlFor="s-desc" error={errors.description?.message} className="sm:col-span-3"><Textarea id="s-desc" rows={2} {...register('description')} /></Field>
      </form>
    </Modal>
  );
}
