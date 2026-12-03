'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Textarea } from '@workora/shared/components/ui/input';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { RecruitmentMessages } from '@/features/recruitment/messages';
import { when } from '../format';
import { useRefreshRecruitment } from '../hooks/useRecruitment';
import { noteSchema, type NoteForm } from '../schemas/recruitment.schema';
import { recruitmentService as svc } from '../services/recruitment.service';
import type { CandidateNote } from '../types';

/** Notes and activity, oldest first, with a box for a new note. */
export function CandidateTimeline({ candidateId, notes, canNote }: { candidateId: number; notes: CandidateNote[]; canNote: boolean }) {
  const refresh = useRefreshRecruitment();
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<NoteForm>({
    resolver: zodResolver(noteSchema), defaultValues: { body: '' },
  });

  const onSubmit = async (v: NoteForm) => {
    try {
      await svc.addNote(candidateId, v.body);
      reset({ body: '' });
      toast.success(RecruitmentMessages.NoteAdded);
      await refresh();
    } catch (e) {
      const msg = applyServerErrors(e, setError, ['body']);
      if (msg) toast.error(msg);
    }
  };

  return (
    <div>
      {notes.length === 0 && <p className="text-sm text-slate-500">Nothing yet.</p>}
      <ol className="space-y-3">
        {notes.map((n) => n.kind === 2 ? (
          <li key={n.id} className="flex gap-2 text-sm text-slate-500">
            <span className="mt-2 h-1.5 w-1.5 shrink-0 rounded-full bg-slate-300 dark:bg-slate-600" aria-hidden />
            <span><span className="font-medium text-slate-700 dark:text-slate-300">{n.authorName}</span> {n.body.charAt(0).toLowerCase() + n.body.slice(1)} <span className="whitespace-nowrap text-xs">· {when(n.createdAt)}</span></span>
          </li>
        ) : (
          <li key={n.id} className="rounded-lg border border-slate-200 p-3 text-sm dark:border-slate-800">
            <p className="mb-1 text-xs text-slate-500"><span className="font-medium text-slate-800 dark:text-slate-200">{n.authorName}</span> · {when(n.createdAt)}</p>
            <p className="whitespace-pre-line text-slate-800 dark:text-slate-200">{n.body}</p>
          </li>
        ))}
      </ol>
      {canNote && (
        <form className="mt-4 space-y-2" onSubmit={handleSubmit(onSubmit)} noValidate>
          <label htmlFor="cn-body" className="sr-only">Note</label>
          <Textarea id="cn-body" rows={2} placeholder="Add a note for the hiring team" aria-invalid={!!errors.body} {...register('body')} />
          {errors.body && <p className="text-sm text-red-600">{errors.body.message}</p>}
          <div className="flex justify-end"><Button type="submit" size="sm" loading={isSubmitting}>Add note</Button></div>
        </form>
      )}
    </div>
  );
}
