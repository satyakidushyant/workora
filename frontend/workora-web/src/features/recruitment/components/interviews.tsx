'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { CalendarClock, MessageSquareText, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Alert, EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { RecruitmentMessages } from '@/features/recruitment/messages';
import { fromLocalInput, toLocalInput, when } from '../format';
import { useRefreshRecruitment } from '../hooks/useRecruitment';
import { feedbackSchema, interviewSchema, type FeedbackForm, type InterviewForm } from '../schemas/recruitment.schema';
import { recruitmentService as svc } from '../services/recruitment.service';
import { InterviewResult, InterviewStatus, type Interview, type InterviewResultCode } from '../types';
import { ResultBadge, Stars } from './badges';

/** Schedule a new round for a candidate, or move an existing one. */
export function InterviewModal({ open, onOpenChange, candidateId, interview }: {
  open: boolean; onOpenChange: (v: boolean) => void; candidateId: number; interview?: Interview;
}) {
  const refresh = useRefreshRecruitment();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<InterviewForm>({ resolver: zodResolver(interviewSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(interview
      ? { interviewerEmployeeId: interview.interviewerId, scheduledAt: toLocalInput(interview.scheduledAt), locationOrLink: interview.locationOrLink }
      : { interviewerEmployeeId: undefined as unknown as number, scheduledAt: '', locationOrLink: '' });
  }, [open, interview, reset]);

  const onSubmit = async (v: InterviewForm) => {
    setFormError(null);
    const input = { ...v, scheduledAt: fromLocalInput(v.scheduledAt) };
    try {
      if (interview) await svc.reschedule(interview.id, input);
      else await svc.schedule(candidateId, input);
      toast.success(interview ? RecruitmentMessages.InterviewRescheduled : RecruitmentMessages.InterviewScheduled);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['interviewerEmployeeId', 'scheduledAt', 'locationOrLink']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={interview ? `Move round ${interview.round}` : 'Schedule an interview'}
      description="The interviewer sees the round under My interviews and gives feedback there."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="interview-form" loading={isSubmitting}>{interview ? 'Save' : 'Schedule'}</Button>
      </>}>
      <form id="interview-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Interviewer" htmlFor="iv-emp" error={errors.interviewerEmployeeId?.message}>
          <Controller control={control} name="interviewerEmployeeId" render={({ field }) => (
            <EmployeePicker id="iv-emp" value={field.value ?? null} onChange={(v) => field.onChange(v ?? undefined)} invalid={!!errors.interviewerEmployeeId} />
          )} />
        </Field>
        <Field label="When" htmlFor="iv-at" error={errors.scheduledAt?.message} hint="In your time zone.">
          <Input id="iv-at" type="datetime-local" aria-invalid={!!errors.scheduledAt} {...register('scheduledAt')} />
        </Field>
        <Field label="Where" htmlFor="iv-where" error={errors.locationOrLink?.message}>
          <Input id="iv-where" placeholder="Room 2, or a video call link" aria-invalid={!!errors.locationOrLink} {...register('locationOrLink')} />
        </Field>
      </form>
    </Modal>
  );
}

/** The interviewer's verdict on their round. */
export function FeedbackModal({ open, onOpenChange, interview, candidateName }: {
  open: boolean; onOpenChange: (v: boolean) => void; interview: Interview; candidateName: string;
}) {
  const refresh = useRefreshRecruitment();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<FeedbackForm>({ resolver: zodResolver(feedbackSchema) });

  useEffect(() => { if (open) { setFormError(null); reset({ result: 0, rating: 0, feedback: '' }); } }, [open, reset]);

  const onSubmit = async (v: FeedbackForm) => {
    setFormError(null);
    try {
      await svc.feedback(interview.id, { ...v, result: v.result as InterviewResultCode });
      toast.success(RecruitmentMessages.FeedbackSent);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['result', 'rating', 'feedback']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`Feedback on ${candidateName}`}
      description={`Round ${interview.round}, ${when(interview.scheduledAt)}. Feedback cannot be changed once saved.`}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="feedback-form" loading={isSubmitting}>Save feedback</Button>
      </>}>
      <form id="feedback-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Verdict" htmlFor="fb-result" error={errors.result?.message}>
            <Select id="fb-result" autoFocus aria-invalid={!!errors.result} {...register('result', { valueAsNumber: true })}>
              <option value={0}>Choose…</option>
              {Object.entries(InterviewResult).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Rating" htmlFor="fb-rating" error={errors.rating?.message}>
            <Select id="fb-rating" aria-invalid={!!errors.rating} {...register('rating', { valueAsNumber: true })}>
              <option value={0}>Choose…</option>
              {[5, 4, 3, 2, 1].map((n) => <option key={n} value={n}>{n} – {['', 'Poor', 'Weak', 'Fair', 'Good', 'Excellent'][n]}</option>)}
            </Select>
          </Field>
        </div>
        <Field label="Feedback" htmlFor="fb-text" error={errors.feedback?.message} hint="Strengths, gaps, and what the next round should probe.">
          <Textarea id="fb-text" rows={5} aria-invalid={!!errors.feedback} {...register('feedback')} />
        </Field>
      </form>
    </Modal>
  );
}

/** Interview rounds of one candidate, with what the viewer may do with each. */
export function InterviewList({ interviews, candidateId, candidateName }: { interviews: Interview[]; candidateId: number; candidateName: string }) {
  const refresh = useRefreshRecruitment();
  const [moving, setMoving] = useState<Interview | null>(null);
  const [cancelling, setCancelling] = useState<Interview | null>(null);
  const [rating, setRating] = useState<Interview | null>(null);

  const cancel = async () => {
    if (!cancelling) return;
    try {
      await svc.cancelInterview(cancelling.id);
      toast.success(RecruitmentMessages.InterviewCancelled);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  if (interviews.length === 0) return <EmptyState title="No interviews yet" description="Schedule the first round when the candidate is shortlisted." />;

  return (
    <>
      <ol className="divide-y divide-slate-100 dark:divide-slate-800">
        {interviews.map((i) => (
          <li key={i.id} className={cn('py-3', i.status === 3 && 'opacity-60')}>
            <div className="flex flex-wrap items-start justify-between gap-2">
              <div className="text-sm">
                <p className="font-medium text-slate-900 dark:text-slate-100">
                  Round {i.round} · {i.interviewerName}
                  {i.status !== 1 && <span className="ml-2 text-xs font-normal text-slate-500">{InterviewStatus[i.status]}</span>}
                </p>
                <p className="text-slate-500">{when(i.scheduledAt)} · <Where value={i.locationOrLink} /></p>
              </div>
              <div className="flex flex-wrap gap-2">
                {i.actions.feedback && <Button size="sm" onClick={() => setRating(i)}><MessageSquareText className="h-4 w-4" aria-hidden /> Give feedback</Button>}
                {i.actions.reschedule && <Button size="sm" variant="secondary" onClick={() => setMoving(i)}><CalendarClock className="h-4 w-4" aria-hidden /> Move</Button>}
                {i.actions.cancel && <Button size="sm" variant="ghost" onClick={() => setCancelling(i)}><X className="h-4 w-4" aria-hidden /> Cancel</Button>}
              </div>
            </div>
            {i.status === 2 && i.result && (
              <div className="mt-2 rounded-lg bg-slate-50 p-3 text-sm dark:bg-slate-800/60">
                <p className="mb-1 flex items-center gap-2"><ResultBadge result={i.result} />{i.rating != null && <Stars rating={i.rating} />}</p>
                {i.feedback && <p className="whitespace-pre-line text-slate-700 dark:text-slate-300">{i.feedback}</p>}
              </div>
            )}
          </li>
        ))}
      </ol>
      <InterviewModal open={!!moving} onOpenChange={(v) => !v && setMoving(null)} candidateId={candidateId} interview={moving ?? undefined} />
      {rating && <FeedbackModal open onOpenChange={(v) => !v && setRating(null)} interview={rating} candidateName={candidateName} />}
      <ConfirmModal open={!!cancelling} onOpenChange={(v) => !v && setCancelling(null)} danger
        title={`Cancel round ${cancelling?.round ?? ''}?`} confirmLabel="Cancel interview"
        description="The interviewer no longer sees it. Later rounds are numbered as if it never happened."
        onConfirm={cancel} />
    </>
  );
}

/** A meeting link becomes a link; anything else is shown as text. */
export function Where({ value }: { value: string }) {
  return /^https?:\/\//i.test(value)
    ? <a href={value} target="_blank" rel="noopener noreferrer" className="text-brand-600 hover:underline">Join link</a>
    : <span>{value}</span>;
}
