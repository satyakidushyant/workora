'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshSwaps, useSwapOptions } from '../hooks/useShifts';
import { SwapMessages as Msg } from '../messages';
import { swapNoteSchema, swapSchema, type SwapForm, type SwapNoteForm } from '../schemas/swap.schema';
import { shiftsService as svc } from '../services/shifts.service';
import { slotText, takesNote } from '../swaps';
import type { ShiftSwap, SwapAction } from '../types';

/** Ask a colleague to swap shifts on a day: the day, who works another shift then, and why. */
export function SwapRequestModal({ open, firstDay, onOpenChange }: { open: boolean; firstDay: string; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshSwaps();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, watch, setValue, setError, formState: { errors, isSubmitting } } = useForm<SwapForm>({
    resolver: zodResolver(swapSchema),
    defaultValues: { swapDate: firstDay, colleagueId: 0, reason: '' },
  });
  useEffect(() => { if (open) { setFormError(null); reset({ swapDate: firstDay, colleagueId: 0, reason: '' }); } }, [open, firstDay, reset]);
  const day = watch('swapDate');
  const { data: options, isLoading } = useSwapOptions(open && /^\d{4}-\d{2}-\d{2}$/.test(day) ? day : null);
  useEffect(() => { setValue('colleagueId', 0); }, [day, setValue]);

  const onSubmit = async (v: SwapForm) => {
    setFormError(null);
    try {
      await svc.askSwap({ colleagueId: v.colleagueId, swapDate: v.swapDate, reason: v.reason });
      toast.success(Msg.Requested);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const err = ApiError.from(e);
      let placed = false;
      for (const fe of err.fieldErrors) {
        const name = fe.field === 'colleagueId' || fe.field === 'swapDate' || fe.field === 'reason' ? fe.field : null;
        if (name) { setError(name, { message: fe.message }); placed = true; }
      }
      if (!placed) setFormError(err.message);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={Msg.AskTitle}
      description={Msg.AskDescription}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button type="submit" form="swap-form" loading={isSubmitting}>{Msg.Send}</Button></>}
    >
      <form id="swap-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label={Msg.Day} htmlFor="swap-day" error={errors.swapDate?.message}>
          <Input id="swap-day" type="date" min={options?.earliestDate} max={options?.latestDate} {...register('swapDate')} />
        </Field>
        <div className="rounded-lg bg-slate-50 p-3 text-sm dark:bg-slate-800/50">
          <p className="text-xs text-slate-500">{Msg.YourShift}</p>
          <p className="font-medium">{isLoading ? '…' : options?.myShift ? slotText(options.myShift) : Msg.NoShiftThatDay}</p>
        </div>
        <Field label={Msg.Colleague} htmlFor="swap-colleague" error={errors.colleagueId?.message}>
          <Select id="swap-colleague" disabled={!options?.colleagues.length} {...register('colleagueId', { valueAsNumber: true })}>
            <option value={0}>{options && !options.colleagues.length ? Msg.NoColleagues : Msg.ChooseColleague}</option>
            {options?.colleagues.map((c) => (
              <option key={c.employeeId} value={c.employeeId}>{`${c.name} (${c.employeeCode}) · ${slotText(c.shift)}`}</option>
            ))}
          </Select>
        </Field>
        <Field label={Msg.Reason} htmlFor="swap-reason" error={errors.reason?.message}>
          <Textarea id="swap-reason" rows={2} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}

/** Confirm an action on a swap, with an optional note where it takes one. */
export function SwapActionModal({ target, onOpenChange }: { target: { swap: ShiftSwap; action: SwapAction } | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshSwaps();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<SwapNoteForm>({ resolver: zodResolver(swapNoteSchema) });
  useEffect(() => { if (target) { setFormError(null); reset({ note: '' }); } }, [target, reset]);
  if (!target) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const { swap: s, action } = target;
  const text = Msg.Actions[action];

  const onSubmit = async (v: SwapNoteForm) => {
    setFormError(null);
    try {
      await svc.actOnSwap(s.id, action, v.note || null);
      toast.success(text.done);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  const danger = action === 'decline' || action === 'reject' || action === 'cancel';
  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={text.title}
      description={text.description}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button type="submit" form="swap-action-form" loading={isSubmitting} variant={danger ? 'danger' : 'primary'}>{text.label}</Button></>}
    >
      <form id="swap-action-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <dl className="grid grid-cols-2 gap-3 rounded-lg bg-slate-50 p-3 text-sm dark:bg-slate-800/50">
          <div><dt className="text-xs text-slate-500">{Msg.Day}</dt><dd>{formatDate(s.swapDate, 'EEE dd MMM yyyy')}</dd></div>
          <div><dt className="text-xs text-slate-500">{Msg.Reason}</dt><dd>{s.reason}</dd></div>
          <div><dt className="text-xs text-slate-500">{s.requesterName}</dt><dd>{slotText(s.requesterShift)} → {s.colleagueShift.name}</dd></div>
          <div><dt className="text-xs text-slate-500">{s.colleagueName}</dt><dd>{slotText(s.colleagueShift)} → {s.requesterShift.name}</dd></div>
        </dl>
        {takesNote(action) && (
          <Field label={action === 'reject' || action === 'decline' ? Msg.ReasonForRejecting : Msg.Note} htmlFor="swap-note" error={errors.note?.message}>
            <Textarea id="swap-note" rows={2} {...register('note')} />
          </Field>
        )}
      </form>
    </Modal>
  );
}
