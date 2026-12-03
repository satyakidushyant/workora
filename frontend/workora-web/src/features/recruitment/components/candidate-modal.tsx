'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { RecruitmentMessages } from '@/features/recruitment/messages';
import { useRefreshRecruitment } from '../hooks/useRecruitment';
import { candidateSchema, type CandidateForm } from '../schemas/recruitment.schema';
import { recruitmentService as svc } from '../services/recruitment.service';
import type { Candidate, CandidateDetail } from '../types';

const fields = ['firstName', 'lastName', 'email', 'phone', 'source', 'resumeUrl'] as const;

/** Add a candidate to an open posting, or correct their details. */
export function CandidateModal({ open, onOpenChange, jobId, candidate, onSaved }: {
  open: boolean;
  onOpenChange: (v: boolean) => void;
  jobId: number;
  candidate?: Candidate;
  onSaved?: (d: CandidateDetail) => void;
}) {
  const refresh = useRefreshRecruitment();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<CandidateForm>({ resolver: zodResolver(candidateSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset({
      firstName: candidate?.firstName ?? '', lastName: candidate?.lastName ?? '', email: candidate?.email ?? '',
      phone: candidate?.phone ?? '', source: candidate?.source ?? '', resumeUrl: candidate?.resumeUrl ?? '',
    });
  }, [open, candidate, reset]);

  const onSubmit = async (v: CandidateForm) => {
    setFormError(null);
    const input = { ...v, phone: v.phone || null, source: v.source || null, resumeUrl: v.resumeUrl || null };
    try {
      const d = candidate ? await svc.updateCandidate(candidate.id, input) : await svc.addCandidate(jobId, input);
      toast.success(candidate ? RecruitmentMessages.CandidateSaved : RecruitmentMessages.CandidateAdded(d.candidate.fullName));
      await refresh();
      onOpenChange(false);
      onSaved?.(d);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={candidate ? 'Edit candidate' : 'Add a candidate'}
      description={candidate ? undefined : 'They start at Applied. One application per email address for each posting.'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="candidate-form" loading={isSubmitting}>{candidate ? 'Save' : 'Add candidate'}</Button>
      </>}>
      <form id="candidate-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="First name" htmlFor="cd-first" error={errors.firstName?.message}>
            <Input id="cd-first" autoFocus aria-invalid={!!errors.firstName} {...register('firstName')} />
          </Field>
          <Field label="Last name" htmlFor="cd-last" error={errors.lastName?.message}>
            <Input id="cd-last" aria-invalid={!!errors.lastName} {...register('lastName')} />
          </Field>
          <Field label="Email" htmlFor="cd-email" error={errors.email?.message}>
            <Input id="cd-email" type="email" aria-invalid={!!errors.email} {...register('email')} />
          </Field>
          <Field label="Phone" htmlFor="cd-phone" error={errors.phone?.message} hint="Optional">
            <Input id="cd-phone" type="tel" aria-invalid={!!errors.phone} {...register('phone')} />
          </Field>
          <Field label="Where they came from" htmlFor="cd-source" error={errors.source?.message} hint="Referral, job board, campus…">
            <Input id="cd-source" {...register('source')} />
          </Field>
          <Field label="Resume link" htmlFor="cd-cv" error={errors.resumeUrl?.message} hint="Optional, https://…">
            <Input id="cd-cv" type="url" aria-invalid={!!errors.resumeUrl} {...register('resumeUrl')} />
          </Field>
        </div>
      </form>
    </Modal>
  );
}
