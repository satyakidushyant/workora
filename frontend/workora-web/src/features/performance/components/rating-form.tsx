'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshPerformance } from '../hooks/usePerformance';
import { ratingSchema, type RatingForm } from '../schemas/performance.schema';
import { performanceService as svc } from '../services/performance.service';
import type { ReviewStep } from '../types';
import { RatingInput } from './review-bits';
import { PerformanceMessages } from '@/features/performance/messages';

const done: Record<ReviewStep, string> = { 'self-review': PerformanceMessages.SelfReviewHandedIn, 'manager-review': PerformanceMessages.ReviewSentToHR, finalize: PerformanceMessages.ReviewIsFinal };

/** Rating plus comments for one step of a review. */
export function RatingFormCard({ reviewId, step, label, hint, submitLabel, initialRating }: {
  reviewId: number;
  step: ReviewStep;
  label: string;
  hint?: string;
  submitLabel: string;
  initialRating?: number | null;
}) {
  const refresh = useRefreshPerformance();
  const required = step !== 'finalize';
  const [formError, setFormError] = useState<string | null>(null);
  const { control, register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<RatingForm>({
    resolver: zodResolver(ratingSchema(required)),
  });

  useEffect(() => { reset({ rating: initialRating ?? undefined, comments: '' }); }, [reset, initialRating]);

  const onSubmit = async (v: RatingForm) => {
    setFormError(null);
    try {
      await svc.rate(reviewId, step, v);
      toast.success(done[step]);
      await refresh();
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['rating', 'comments']));
    }
  };

  const id = `rf-${step}`;
  return (
    <form className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
      {formError && <Alert tone="danger" title={formError} />}
      <Field label={label} htmlFor={`${id}-rating`} error={errors.rating?.message} hint={hint}>
        <Controller control={control} name="rating" render={({ field }) => (
          <RatingInput id={`${id}-rating`} value={field.value} onChange={field.onChange} invalid={!!errors.rating} />
        )} />
      </Field>
      <Field label={required ? 'Comments' : 'Note (optional)'} htmlFor={`${id}-comments`} error={errors.comments?.message}>
        <Textarea id={`${id}-comments`} rows={4} aria-invalid={!!errors.comments} {...register('comments')} />
      </Field>
      <div className="flex justify-end"><Button type="submit" loading={isSubmitting}>{submitLabel}</Button></div>
    </form>
  );
}
