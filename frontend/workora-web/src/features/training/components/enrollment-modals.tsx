'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Star } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { TrainingMessages } from '@/features/training/messages';
import { useRefreshTraining } from '../hooks/useTraining';
import { feedbackSchema, outcomeSchema, reasonSchema, type FeedbackForm, type OutcomeForm, type ReasonForm } from '../schemas/training.schema';
import { trainingService as svc } from '../services/training.service';
import type { TrainingEnrollment, TrainingProgram } from '../types';

type ModalProps = { open: boolean; onOpenChange: (v: boolean) => void };

/** HR records whether the employee completed the program, with an optional score. */
export function OutcomeModal({ enrollment, open, onOpenChange }: ModalProps & { enrollment: TrainingEnrollment | null }) {
  const refresh = useRefreshTraining();
  const [formError, setFormError] = useState<string | null>(null);
  const { control, register, handleSubmit, reset, watch, setError, formState: { errors, isSubmitting } } =
    useForm<OutcomeForm>({ resolver: zodResolver(outcomeSchema) });

  useEffect(() => {
    if (open && enrollment) {
      setFormError(null);
      reset({ completed: enrollment.status !== 3, score: enrollment.score == null ? '' : String(enrollment.score) });
    }
  }, [open, enrollment, reset]);

  const completed = watch('completed');

  const onSubmit = async (v: OutcomeForm) => {
    if (!enrollment) return;
    setFormError(null);
    try {
      await svc.recordOutcome(enrollment.id, v.completed, v.completed && v.score ? Number(v.score) : null);
      toast.success(TrainingMessages.OutcomeSaved);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['completed', 'score']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`Outcome for ${enrollment?.employeeName ?? ''}`}
      description="Marking someone as not completed clears their score and feedback."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="training-outcome" loading={isSubmitting}>Save</Button>
      </>}>
      <form id="training-outcome" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Controller control={control} name="completed" render={({ field }) => (
          <fieldset className="space-y-2">
            <legend className="mb-1 text-sm font-medium text-slate-700 dark:text-slate-300">Result</legend>
            {[{ v: true, l: 'Completed' }, { v: false, l: 'Did not complete' }].map((o) => (
              <label key={o.l} className="flex items-center gap-2 text-sm">
                <input type="radio" name="to-completed" className="h-4 w-4" checked={field.value === o.v} onChange={() => field.onChange(o.v)} /> {o.l}
              </label>
            ))}
          </fieldset>
        )} />
        {completed && (
          <Field label="Score" htmlFor="to-score" error={errors.score?.message} hint="Optional, out of 100.">
            <Input id="to-score" type="number" inputMode="numeric" min={0} max={100} step={1} className="w-32" aria-invalid={!!errors.score} {...register('score')} />
          </Field>
        )}
      </form>
    </Modal>
  );
}

/** The employee rates a program they completed. Once only. */
export function FeedbackModal({ enrollment, programTitle, open, onOpenChange }: ModalProps & { enrollment: TrainingEnrollment | null; programTitle: string }) {
  const refresh = useRefreshTraining();
  const [formError, setFormError] = useState<string | null>(null);
  const { control, register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } =
    useForm<FeedbackForm>({ resolver: zodResolver(feedbackSchema) });

  useEffect(() => { if (open) { setFormError(null); reset({ rating: 0, comment: '' }); } }, [open, reset]);

  const onSubmit = async (v: FeedbackForm) => {
    if (!enrollment) return;
    setFormError(null);
    try {
      await svc.giveFeedback(enrollment.id, v.rating, v.comment || null);
      toast.success(TrainingMessages.FeedbackSent);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['rating', 'comment']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`How was ${programTitle}?`}
      description="Your rating helps HR plan the next programs. You can give it once. Only HR sees your comment."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="training-feedback" loading={isSubmitting}>Send</Button>
      </>}>
      <form id="training-feedback" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Controller control={control} name="rating" render={({ field }) => (
          <fieldset>
            <legend className="mb-1 text-sm font-medium text-slate-700 dark:text-slate-300">Rating</legend>
            <div className="flex gap-1">
              {[1, 2, 3, 4, 5].map((n) => (
                <button key={n} type="button" aria-label={`${n} of 5 stars`} aria-pressed={field.value === n} onClick={() => field.onChange(n)}
                  className="rounded p-1 hover:bg-slate-100 focus-visible:outline-2 focus-visible:outline-brand-500 dark:hover:bg-slate-800">
                  <Star aria-hidden className={cn('h-6 w-6', n <= field.value ? 'fill-amber-400 text-amber-400' : 'text-slate-300 dark:text-slate-600')} />
                </button>
              ))}
            </div>
            {errors.rating && <p className="mt-1 text-sm text-red-600 dark:text-red-400">{errors.rating.message}</p>}
          </fieldset>
        )} />
        <Field label="Comment" htmlFor="tf-comment" error={errors.comment?.message} hint="Optional.">
          <Textarea id="tf-comment" rows={3} {...register('comment')} />
        </Field>
      </form>
    </Modal>
  );
}

/** Cancels a program that is a draft or open. */
export function CancelProgramModal({ program, open, onOpenChange }: ModalProps & { program: TrainingProgram }) {
  const refresh = useRefreshTraining();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<ReasonForm>({ resolver: zodResolver(reasonSchema) });

  useEffect(() => { if (open) { reset({ reason: '' }); setFormError(null); } }, [open, reset]);

  const onSubmit = async (v: ReasonForm) => {
    setFormError(null);
    try {
      await svc.cancel(program.id, v.reason);
      toast.success(TrainingMessages.Cancelled);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['reason']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Cancel this program?"
      description={program.enrolled > 0 ? `${program.enrolled} enrolled ${program.enrolled === 1 ? 'person sees' : 'people see'} the reason in their training.` : 'It stays in the list as cancelled.'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Back</Button>
        <Button type="submit" form="training-cancel" variant="danger" loading={isSubmitting}>Cancel program</Button>
      </>}>
      <form id="training-cancel" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Reason" htmlFor="tc-reason" error={errors.reason?.message}>
          <Textarea id="tc-reason" rows={3} aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}
