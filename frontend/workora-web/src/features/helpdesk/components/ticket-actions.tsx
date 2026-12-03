'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Check, CircleCheck, Hand, Play, RotateCcw, SlidersHorizontal, UserPlus, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { HelpdeskMessages } from '@/features/helpdesk/messages';
import { isOpen } from '../format';
import { useRefreshTickets } from '../hooks/useHelpdesk';
import { assignSchema, reopenSchema, resolveSchema, triageSchema, type AssignForm, type MoveForm, type TriageForm } from '../schemas/helpdesk.schema';
import { helpdeskService as svc } from '../services/helpdesk.service';
import { TicketCategory, TicketPriority, type Ticket, type TicketCategoryCode, type TicketPriorityCode } from '../types';

type Dialog = 'assign' | 'resolve' | 'reopen' | 'close' | 'triage';

/** The buttons for what the signed-in user may do with the ticket now. */
export function TicketActionButtons({ ticket }: { ticket: Ticket }) {
  const refresh = useRefreshTickets();
  const [busy, setBusy] = useState<'take' | 'start' | null>(null);
  const [dialog, setDialog] = useState<Dialog | null>(null);
  const a = ticket.actions;
  const close = (v: boolean) => !v && setDialog(null);
  const withdrawing = isOpen(ticket);

  const quick = async (what: 'take' | 'start') => {
    setBusy(what);
    try {
      if (what === 'take') await svc.assign(ticket.id);
      else await svc.move(ticket.id, 'start');
      toast.success(what === 'take' ? HelpdeskMessages.TicketTaken : HelpdeskMessages.Started);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const closeTicket = async () => {
    try {
      await svc.move(ticket.id, 'close');
      toast.success(withdrawing ? HelpdeskMessages.Withdrawn : HelpdeskMessages.Closed);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  return (
    <div className="flex flex-wrap gap-2">
      {a.take && <Button loading={busy === 'take'} onClick={() => quick('take')}><Hand className="h-4 w-4" aria-hidden /> Take it</Button>}
      {a.start && <Button loading={busy === 'start'} onClick={() => quick('start')}><Play className="h-4 w-4" aria-hidden /> Start</Button>}
      {a.resolve && <Button onClick={() => setDialog('resolve')}><CircleCheck className="h-4 w-4" aria-hidden /> Resolve</Button>}
      {a.close && !withdrawing && <Button onClick={() => setDialog('close')}><Check className="h-4 w-4" aria-hidden /> Close ticket</Button>}
      {a.reopen && <Button variant="secondary" onClick={() => setDialog('reopen')}><RotateCcw className="h-4 w-4" aria-hidden /> Still a problem</Button>}
      {a.assign && <Button variant="secondary" onClick={() => setDialog('assign')}><UserPlus className="h-4 w-4" aria-hidden /> {ticket.assigneeId ? 'Reassign' : 'Assign'}</Button>}
      {a.triage && <Button variant="secondary" onClick={() => setDialog('triage')}><SlidersHorizontal className="h-4 w-4" aria-hidden /> Category and priority</Button>}
      {a.close && withdrawing && <Button variant="secondary" onClick={() => setDialog('close')}><X className="h-4 w-4" aria-hidden /> Withdraw</Button>}

      <AssignModal ticket={ticket} open={dialog === 'assign'} onOpenChange={close} />
      <TriageModal ticket={ticket} open={dialog === 'triage'} onOpenChange={close} />
      <MoveModal ticket={ticket} move="resolve" open={dialog === 'resolve'} onOpenChange={close} />
      <MoveModal ticket={ticket} move="reopen" open={dialog === 'reopen'} onOpenChange={close} />
      <ConfirmModal open={dialog === 'close'} onOpenChange={close}
        title={withdrawing ? 'Withdraw this ticket?' : 'Close this ticket?'} danger={withdrawing}
        confirmLabel={withdrawing ? 'Withdraw' : 'Close ticket'}
        description={withdrawing ? 'Use this when you no longer need help. The helpdesk will stop working on it.' : 'The ticket is done and cannot be reopened after this. Raise a new one if the problem comes back.'}
        onConfirm={closeTicket} />
    </div>
  );
}

function AssignModal({ ticket, open, onOpenChange }: { ticket: Ticket; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshTickets();
  const [formError, setFormError] = useState<string | null>(null);
  const { control, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<AssignForm>({ resolver: zodResolver(assignSchema) });

  useEffect(() => { if (open) { reset({ assigneeId: undefined as unknown as number }); setFormError(null); } }, [open, reset]);

  const onSubmit = async (v: AssignForm) => {
    setFormError(null);
    try {
      await svc.assign(ticket.id, v.assigneeId);
      toast.success(HelpdeskMessages.TicketAssigned);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['assigneeId']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={ticket.assigneeId ? 'Reassign ticket' : 'Assign ticket'}
      description="The person you choose sees the ticket under Helpdesk → Assigned to me and works it from there."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="assign-ticket" loading={isSubmitting}>Assign</Button>
      </>}>
      <form id="assign-ticket" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Who handles it" htmlFor="at-emp" error={errors.assigneeId?.message}>
          <Controller control={control} name="assigneeId" render={({ field }) => (
            <EmployeePicker id="at-emp" value={field.value ?? null} onChange={(v) => field.onChange(v ?? undefined)} invalid={!!errors.assigneeId} />
          )} />
        </Field>
      </form>
    </Modal>
  );
}

function TriageModal({ ticket, open, onOpenChange }: { ticket: Ticket; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshTickets();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, formState: { isSubmitting } } = useForm<TriageForm>({ resolver: zodResolver(triageSchema) });

  useEffect(() => { if (open) { reset({ category: ticket.category, priority: ticket.priority }); setFormError(null); } }, [open, reset, ticket]);

  const onSubmit = async (v: TriageForm) => {
    setFormError(null);
    try {
      await svc.triage(ticket.id, v.category as TicketCategoryCode, v.priority as TicketPriorityCode);
      toast.success(HelpdeskMessages.TicketUpdated);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Category and priority"
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="triage-ticket" loading={isSubmitting}>Save</Button>
      </>}>
      <form id="triage-ticket" className="grid gap-4 sm:grid-cols-2" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <div className="sm:col-span-2"><Alert tone="danger" title={formError} /></div>}
        <Field label="Category" htmlFor="tr-cat">
          <Select id="tr-cat" {...register('category', { valueAsNumber: true })}>
            {Object.entries(TicketCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
          </Select>
        </Field>
        <Field label="Priority" htmlFor="tr-prio">
          <Select id="tr-prio" {...register('priority', { valueAsNumber: true })}>
            {Object.entries(TicketPriority).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
          </Select>
        </Field>
      </form>
    </Modal>
  );
}

const moveCopy = {
  resolve: { title: 'Resolve ticket', label: 'How was it solved', button: 'Resolve', done: HelpdeskMessages.Resolved, schema: resolveSchema,
    description: (t: Ticket) => `${t.raisedByName} sees this and closes the ticket, or reopens it if the problem is still there.` },
  reopen: { title: 'Still a problem', label: 'What is still wrong', button: 'Reopen ticket', done: HelpdeskMessages.Reopened, schema: reopenSchema,
    description: (t: Ticket) => (t.assigneeName ? `The ticket goes back to ${t.assigneeName}.` : 'The ticket goes back to the helpdesk.') },
} as const;

function MoveModal({ ticket, move, open, onOpenChange }: { ticket: Ticket; move: 'resolve' | 'reopen'; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshTickets();
  const copy = moveCopy[move];
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<MoveForm>({ resolver: zodResolver(copy.schema) });

  useEffect(() => { if (open) { reset({ comment: '' }); setFormError(null); } }, [open, reset]);

  const onSubmit = async (v: MoveForm) => {
    setFormError(null);
    try {
      await svc.move(ticket.id, move, v.comment);
      toast.success(copy.done);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['comment']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={copy.title} description={copy.description(ticket)}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form={`ticket-${move}`} loading={isSubmitting}>{copy.button}</Button>
      </>}>
      <form id={`ticket-${move}`} className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label={copy.label} htmlFor={`tm-${move}`} error={errors.comment?.message}>
          <Textarea id={`tm-${move}`} rows={4} autoFocus aria-invalid={!!errors.comment} {...register('comment')} />
        </Field>
      </form>
    </Modal>
  );
}
