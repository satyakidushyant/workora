'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Textarea } from '@workora/shared/components/ui/input';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshTasks } from '../hooks/useTasks';
import { commentSchema, type CommentForm } from '../schemas/task.schema';
import { tasksService as svc } from '../services/tasks.service';
import type { TaskComment } from '../types';

const when = (iso: string) => new Date(iso).toLocaleString('en-GB', { day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit' });

/** Comments and activity, oldest first, with a box to add a comment. */
export function TaskComments({ taskId, comments, canComment }: { taskId: number; comments: TaskComment[]; canComment: boolean }) {
  const refresh = useRefreshTasks();
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<CommentForm>({
    resolver: zodResolver(commentSchema), defaultValues: { body: '' },
  });

  const onSubmit = async (v: CommentForm) => {
    try {
      await svc.comment(taskId, v.body);
      reset({ body: '' });
      await refresh();
    } catch (e) {
      const msg = applyServerErrors(e, setError, ['body']);
      if (msg) toast.error(msg);
    }
  };

  return (
    <div>
      {comments.length === 0 ? <p className="text-sm text-slate-500">No comments yet.</p> : (
        <ol className="space-y-3">
          {comments.map((c) => c.kind === 2 ? (
            <li key={c.id} className="flex gap-2 text-sm text-slate-500">
              <span className="mt-2 h-1.5 w-1.5 shrink-0 rounded-full bg-slate-300 dark:bg-slate-600" aria-hidden />
              <span><span className="font-medium text-slate-700 dark:text-slate-300">{c.authorName}</span> {c.body.charAt(0).toLowerCase() + c.body.slice(1)} <span className="whitespace-nowrap text-xs">· {when(c.createdAt)}</span></span>
            </li>
          ) : (
            <li key={c.id} className={cn('rounded-lg border p-3 text-sm', c.isMine ? 'border-brand-200 bg-brand-50/50 dark:border-brand-900 dark:bg-brand-950/40' : 'border-slate-200 dark:border-slate-800')}>
              <p className="mb-1 text-xs text-slate-500"><span className="font-medium text-slate-800 dark:text-slate-200">{c.authorName}</span> · {when(c.createdAt)}</p>
              <p className="whitespace-pre-line text-slate-800 dark:text-slate-200">{c.body}</p>
            </li>
          ))}
        </ol>
      )}
      {canComment && (
        <form className="mt-4 space-y-2" onSubmit={handleSubmit(onSubmit)} noValidate>
          <label htmlFor="tc-body" className="sr-only">Comment</label>
          <Textarea id="tc-body" rows={2} placeholder="Add a comment" aria-invalid={!!errors.body} {...register('body')} />
          {errors.body && <p className="text-sm text-red-600">{errors.body.message}</p>}
          <div className="flex justify-end"><Button type="submit" size="sm" loading={isSubmitting}>Comment</Button></div>
        </form>
      )}
    </div>
  );
}
