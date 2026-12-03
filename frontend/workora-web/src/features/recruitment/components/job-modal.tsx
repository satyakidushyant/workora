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
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { EmploymentType } from '@/features/employees/types';
import { RecruitmentMessages } from '@/features/recruitment/messages';
import { useRefreshRecruitment } from '../hooks/useRecruitment';
import { jobSchema, type JobForm } from '../schemas/recruitment.schema';
import { recruitmentService as svc } from '../services/recruitment.service';
import type { EmploymentTypeCode, Job, JobDetail } from '../types';

const fields = ['title', 'departmentId', 'employmentType', 'location', 'experienceYearsMin', 'experienceYearsMax',
  'salaryMin', 'salaryMax', 'openings', 'closingDate', 'description', 'requirements'] as const;
const amount = { setValueAs: (v: string) => (v === '' || v == null ? null : Number(v)) };

/** Write a new job posting (saved as a draft) or change one. */
export function JobModal({ open, onOpenChange, job, onSaved }: {
  open: boolean;
  onOpenChange: (v: boolean) => void;
  job?: Job;
  onSaved?: (d: JobDetail) => void;
}) {
  const refresh = useRefreshRecruitment();
  const departments = useLookup('departments');
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<JobForm>({ resolver: zodResolver(jobSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(job
      ? { title: job.title, departmentId: job.departmentId, employmentType: job.employmentType, location: job.location,
        experienceYearsMin: job.experienceYearsMin, experienceYearsMax: job.experienceYearsMax, salaryMin: job.salaryMin, salaryMax: job.salaryMax,
        openings: job.openings, closingDate: job.closingDate ?? '', description: job.description, requirements: job.requirements }
      : { title: '', departmentId: 0, employmentType: 1, location: '', experienceYearsMin: 0, experienceYearsMax: 2, salaryMin: null, salaryMax: null,
        openings: 1, closingDate: '', description: '', requirements: '' });
  }, [open, job, reset]);

  const onSubmit = async (v: JobForm) => {
    setFormError(null);
    const input = { ...v, employmentType: v.employmentType as EmploymentTypeCode, closingDate: v.closingDate || null };
    try {
      const d = job ? await svc.updateJob(job.id, input) : await svc.createJob(input);
      toast.success(job ? RecruitmentMessages.JobSaved : RecruitmentMessages.JobCreated);
      await refresh();
      onOpenChange(false);
      onSaved?.(d);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} wide title={job ? 'Edit job posting' : 'New job posting'}
      description={job ? undefined : 'It is saved as a draft. Open it when you are ready to add candidates.'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="job-form" loading={isSubmitting}>{job ? 'Save' : 'Create draft'}</Button>
      </>}>
      <form id="job-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Job title" htmlFor="jp-title" error={errors.title?.message}>
          <Input id="jp-title" autoFocus placeholder="Backend developer" aria-invalid={!!errors.title} {...register('title')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-3">
          <Field label="Department" htmlFor="jp-dept" error={errors.departmentId?.message}>
            <Select id="jp-dept" aria-invalid={!!errors.departmentId} {...register('departmentId', { valueAsNumber: true })}>
              <option value={0}>Choose…</option>
              {(departments.data ?? []).map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
            </Select>
          </Field>
          <Field label="Employment type" htmlFor="jp-type" error={errors.employmentType?.message}>
            <Select id="jp-type" {...register('employmentType', { valueAsNumber: true })}>
              {Object.entries(EmploymentType).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Location" htmlFor="jp-loc" error={errors.location?.message}>
            <Input id="jp-loc" placeholder="Pune, hybrid" aria-invalid={!!errors.location} {...register('location')} />
          </Field>
        </div>
        <div className="grid gap-4 sm:grid-cols-3">
          <Field label="Experience from (years)" htmlFor="jp-xmin" error={errors.experienceYearsMin?.message}>
            <Input id="jp-xmin" type="number" min={0} {...register('experienceYearsMin', { valueAsNumber: true })} />
          </Field>
          <Field label="Experience to (years)" htmlFor="jp-xmax" error={errors.experienceYearsMax?.message}>
            <Input id="jp-xmax" type="number" min={0} {...register('experienceYearsMax', { valueAsNumber: true })} />
          </Field>
          <Field label="Openings" htmlFor="jp-open" error={errors.openings?.message}>
            <Input id="jp-open" type="number" min={1} {...register('openings', { valueAsNumber: true })} />
          </Field>
        </div>
        <div className="grid gap-4 sm:grid-cols-3">
          <Field label="Yearly pay from" htmlFor="jp-smin" error={errors.salaryMin?.message} hint="Optional">
            <Input id="jp-smin" type="number" min={0} {...register('salaryMin', amount)} />
          </Field>
          <Field label="Yearly pay to" htmlFor="jp-smax" error={errors.salaryMax?.message} hint="Optional">
            <Input id="jp-smax" type="number" min={0} {...register('salaryMax', amount)} />
          </Field>
          <Field label="Applications close" htmlFor="jp-close" error={errors.closingDate?.message} hint="Optional">
            <Input id="jp-close" type="date" {...register('closingDate')} />
          </Field>
        </div>
        <Field label="About the role" htmlFor="jp-desc" error={errors.description?.message}>
          <Textarea id="jp-desc" rows={4} aria-invalid={!!errors.description} {...register('description')} />
        </Field>
        <Field label="What it needs" htmlFor="jp-req" error={errors.requirements?.message} hint="Skills, qualifications, anything a candidate must have.">
          <Textarea id="jp-req" rows={3} aria-invalid={!!errors.requirements} {...register('requirements')} />
        </Field>
      </form>
    </Modal>
  );
}
