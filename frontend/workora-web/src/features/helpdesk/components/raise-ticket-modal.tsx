'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { HelpdeskMessages } from '@/features/helpdesk/messages';
import { useRefreshTickets } from '../hooks/useHelpdesk';
import { ticketSchema, type TicketForm } from '../schemas/helpdesk.schema';
import { helpdeskService as svc } from '../services/helpdesk.service';
import { TicketCategory, TicketPriority, type TicketCategoryCode, type TicketDetail, type TicketPriorityCode } from '../types';

const fields = ['category', 'priority', 'subject', 'description'] as const;

/** Raise a ticket for the signed-in employee. */
export function RaiseTicketModal({ open, onOpenChange, onRaised }: {
  open: boolean;
  onOpenChange: (v: boolean) => void;
  onRaised?: (d: TicketDetail) => void;
}) {
  const refresh = useRefreshTickets();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<TicketForm>({ resolver: zodResolver(ticketSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset({ category: 0, priority: 2, subject: '', description: '' });
  }, [open, reset]);

  const onSubmit = async (v: TicketForm) => {
    setFormError(null);
    try {
      const d = await svc.raise({ ...v, category: v.category as TicketCategoryCode, priority: v.priority as TicketPriorityCode });
      toast.success(HelpdeskMessages.TicketRaised(d.ticket.ticketNumber));
      await refresh();
      onOpenChange(false);
      onRaised?.(d);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Raise a ticket" description="The HR and IT helpdesk will pick it up. You can follow it and reply here."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="ticket-form" loading={isSubmitting}>Raise ticket</Button>
      </>}>
      <form id="ticket-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="What is it about" htmlFor="tk-cat" error={errors.category?.message}>
            <Select id="tk-cat" autoFocus aria-invalid={!!errors.category} {...register('category', { valueAsNumber: true })}>
              <option value={0}>Choose…</option>
              {Object.entries(TicketCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="How urgent" htmlFor="tk-prio" error={errors.priority?.message}>
            <Select id="tk-prio" {...register('priority', { valueAsNumber: true })}>
              {Object.entries(TicketPriority).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
        </div>
        <Field label="Subject" htmlFor="tk-subject" error={errors.subject?.message}>
          <Input id="tk-subject" placeholder="Missing January payslip" aria-invalid={!!errors.subject} {...register('subject')} />
        </Field>
        <Field label="What is the problem" htmlFor="tk-desc" error={errors.description?.message}
          hint="Say what you expected and what happened. Dates and amounts help.">
          <Textarea id="tk-desc" rows={5} aria-invalid={!!errors.description} {...register('description')} />
        </Field>
      </form>
    </Modal>
  );
}
