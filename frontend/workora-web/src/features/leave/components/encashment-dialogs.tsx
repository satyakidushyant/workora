'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { formatMoney } from '@/features/payroll/format';
import { formatDays } from '../format';
import { useEncashmentOptions, useRefreshLeave } from '../hooks/useLeave';
import { LeaveMessages } from '../messages';
import { encashmentNoteSchema, encashmentSchema, type EncashmentForm, type EncashmentNoteForm } from '../schemas/leave.schema';
import { leaveService as svc } from '../services/leave.service';
import type { EncashmentAction, LeaveEncashment } from '../types';

const Msg = LeaveMessages.Encashment;
const fields = ['leaveTypeId', 'days', 'reason'] as const;
const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };

/** Ask to be paid for unused days of an encashable leave type. */
export function AskEncashmentModal({ open, onOpenChange }: { open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshLeave();
  const { data: options, isLoading } = useEncashmentOptions(open);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<EncashmentForm>({ resolver: zodResolver(encashmentSchema) });
  const choices = (options?.types ?? []).filter((t) => t.maxNow > 0 && !t.hasPending);
  const chosen = options?.types.find((t) => t.leaveTypeId === watch('leaveTypeId'));
  const days = watch('days');

  useEffect(() => {
    if (open) { setFormError(null); reset({ leaveTypeId: undefined, days: undefined, reason: '' }); }
  }, [open, reset]);

  const onSubmit = async (v: EncashmentForm) => {
    setFormError(null);
    try {
      await svc.askEncashment(v);
      toast.success(Msg.Asked);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.Ask} description={Msg.Description}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button type="submit" form="encash-form" loading={isSubmitting} disabled={!choices.length}>{Msg.Ask}</Button></>}>
      <form id="encash-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        {!isLoading && !choices.length && <p className="text-sm text-slate-500">{Msg.NothingToEncash}</p>}
        <div className="grid gap-4 sm:grid-cols-3">
          <Field label="Leave" htmlFor="enc-type" error={errors.leaveTypeId?.message} className="sm:col-span-2">
            <Select id="enc-type" aria-invalid={!!errors.leaveTypeId} {...register('leaveTypeId', num)}>
              <option value="">Choose…</option>
              {choices.map((t) => <option key={t.leaveTypeId} value={t.leaveTypeId}>{t.name} ({formatDays(t.availableDays)} available)</option>)}
            </Select>
          </Field>
          <Field label="Days" htmlFor="enc-days" error={errors.days?.message} hint={chosen ? Msg.AtMost(formatDays(chosen.maxNow)) : undefined}>
            <Input id="enc-days" type="number" min={0.5} max={chosen?.maxNow} step={0.5} aria-invalid={!!errors.days} {...register('days', num)} />
          </Field>
        </div>
        {chosen && (
          <p className="rounded-lg bg-slate-50 p-3 text-sm text-slate-600 dark:bg-slate-800/50 dark:text-slate-300">
            {formatDays(chosen.usedThisYear)} of {formatDays(chosen.maxDaysPerYear)} encashed this year
            {chosen.minBalance > 0 ? `; ${formatDays(chosen.minBalance)} must stay in the balance` : ''}.
            {options?.perDay != null && days > 0 && <> About <span className="font-medium tabular-nums">{formatMoney(options.perDay * days)}</span> before tax, paid with the next payroll.</>}
          </p>
        )}
        <Field label="Reason (optional)" htmlFor="enc-reason" error={errors.reason?.message}>
          <Textarea id="enc-reason" rows={2} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}

/** Confirm approving, rejecting or withdrawing an encashment, with an optional note for HR's decisions. */
export function EncashmentActionModal({ target, onOpenChange }: { target: { item: LeaveEncashment; action: EncashmentAction } | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshLeave();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<EncashmentNoteForm>({ resolver: zodResolver(encashmentNoteSchema) });
  useEffect(() => { if (target) { setFormError(null); reset({ note: '' }); } }, [target, reset]);
  if (!target) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const { item, action } = target;
  const text = Msg.Actions[action];

  const onSubmit = async (v: EncashmentNoteForm) => {
    setFormError(null);
    try {
      await svc.actOnEncashment(item.id, action, v.note || null);
      toast.success(text.done);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  return (
    <Modal open onOpenChange={onOpenChange} title={text.title} description={text.description}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button type="submit" form="encash-action-form" loading={isSubmitting} variant={action === 'approve' ? 'primary' : 'danger'}>{text.label}</Button></>}>
      <form id="encash-action-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <dl className="grid grid-cols-2 gap-3 rounded-lg bg-slate-50 p-3 text-sm dark:bg-slate-800/50">
          <div><dt className="text-xs text-slate-500">Employee</dt><dd>{item.employeeName} <span className="text-xs text-slate-500">{item.employeeCode}</span></dd></div>
          <div><dt className="text-xs text-slate-500">Leave</dt><dd>{formatDays(item.days)} of {item.leaveTypeName}</dd></div>
          {item.reason && <div className="col-span-2"><dt className="text-xs text-slate-500">Reason</dt><dd>{item.reason}</dd></div>}
        </dl>
        {action !== 'cancel' && (
          <Field label={action === 'reject' ? Msg.ReasonForRejecting : Msg.Note} htmlFor="encash-note" error={errors.note?.message}>
            <Textarea id="encash-note" rows={2} {...register('note')} />
          </Field>
        )}
      </form>
    </Modal>
  );
}
