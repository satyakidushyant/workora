'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Lock } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Textarea } from '@workora/shared/components/ui/input';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshTickets } from '../hooks/useHelpdesk';
import { replySchema, type ReplyForm } from '../schemas/helpdesk.schema';
import { helpdeskService as svc } from '../services/helpdesk.service';
import type { TicketComment } from '../types';

const when = (iso: string) => new Date(iso).toLocaleString('en-GB', { day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit' });

/** Replies, internal notes (agents only) and activity, oldest first, with a box to reply or add a note. */
export function TicketThread({ ticketId, comments, canReply, canNote }: { ticketId: number; comments: TicketComment[]; canReply: boolean; canNote: boolean }) {
  const refresh = useRefreshTickets();
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<ReplyForm>({
    resolver: zodResolver(replySchema), defaultValues: { body: '', internal: false },
  });
  const internal = watch('internal');

  const onSubmit = async (v: ReplyForm) => {
    try {
      await svc.comment(ticketId, v.body, canNote && v.internal);
      reset({ body: '', internal: v.internal });
      await refresh();
    } catch (e) {
      const msg = applyServerErrors(e, setError, ['body']);
      if (msg) toast.error(msg);
    }
  };

  return (
    <div>
      <ol className="space-y-3">
        {comments.map((c) => c.kind === 3 ? (
          <li key={c.id} className="flex gap-2 text-sm text-slate-500">
            <span className="mt-2 h-1.5 w-1.5 shrink-0 rounded-full bg-slate-300 dark:bg-slate-600" aria-hidden />
            <span><span className="font-medium text-slate-700 dark:text-slate-300">{c.authorName}</span> {c.body.charAt(0).toLowerCase() + c.body.slice(1)} <span className="whitespace-nowrap text-xs">· {when(c.createdAt)}</span></span>
          </li>
        ) : (
          <li key={c.id} className={cn('rounded-lg border p-3 text-sm',
            c.kind === 2 ? 'border-amber-200 bg-amber-50/60 dark:border-amber-900 dark:bg-amber-950/30'
              : c.isMine ? 'border-brand-200 bg-brand-50/50 dark:border-brand-900 dark:bg-brand-950/40' : 'border-slate-200 dark:border-slate-800')}>
            <p className="mb-1 flex items-center gap-1 text-xs text-slate-500">
              {c.kind === 2 && <><Lock className="h-3 w-3" aria-hidden /><span className="font-medium text-amber-700 dark:text-amber-400">Internal note</span> ·</>}
              <span className="font-medium text-slate-800 dark:text-slate-200">{c.authorName}</span> · {when(c.createdAt)}
            </p>
            <p className="whitespace-pre-line text-slate-800 dark:text-slate-200">{c.body}</p>
          </li>
        ))}
      </ol>
      {canReply && (
        <form className="mt-4 space-y-2" onSubmit={handleSubmit(onSubmit)} noValidate>
          <label htmlFor="tt-body" className="sr-only">{internal ? 'Internal note' : 'Reply'}</label>
          <Textarea id="tt-body" rows={3} placeholder={internal ? 'Note for the helpdesk only' : 'Write a reply'} aria-invalid={!!errors.body}
            className={cn(internal && 'border-amber-300 focus:border-amber-500 dark:border-amber-800')} {...register('body')} />
          {errors.body && <p className="text-sm text-red-600">{errors.body.message}</p>}
          <div className="flex items-center justify-between gap-3">
            {canNote ? (
              <label className="inline-flex items-center gap-2 text-sm text-slate-600 dark:text-slate-300">
                <input type="checkbox" className="h-4 w-4 rounded border-slate-300" {...register('internal')} />
                Internal note (the employee will not see it)
              </label>
            ) : <span />}
            <Button type="submit" size="sm" loading={isSubmitting}>{internal && canNote ? 'Add note' : 'Reply'}</Button>
          </div>
        </form>
      )}
    </div>
  );
}
