'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useRouter } from 'next/navigation';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { todayIst } from '@/features/onboarding/format';
import { TrainingMessages } from '@/features/training/messages';
import { useRefreshTraining } from '../hooks/useTraining';
import { programSchema, type ProgramForm } from '../schemas/training.schema';
import { trainingService as svc } from '../services/training.service';
import { TrainingCategory, TrainingMode, type TrainingCategoryCode, type TrainingModeCode, type TrainingProgram, type TrainingProgramInput } from '../types';

const fields = ['title', 'description', 'category', 'mode', 'trainerName', 'location', 'startDate', 'endDate', 'capacity', 'allowSelfEnrol'] as const;

function toInput(v: ProgramForm): TrainingProgramInput {
  return {
    title: v.title, description: v.description || null, category: v.category as TrainingCategoryCode, mode: v.mode as TrainingModeCode,
    trainerName: v.trainerName, location: v.location || null, startDate: v.startDate, endDate: v.endDate,
    capacity: v.capacity ? Number(v.capacity) : null, allowSelfEnrol: v.allowSelfEnrol,
  };
}

/** Creates a draft program, or changes one that is a draft or open. */
export function ProgramModal({ program, open, onOpenChange }: { program: TrainingProgram | null; open: boolean; onOpenChange: (v: boolean) => void }) {
  const router = useRouter();
  const refresh = useRefreshTraining();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, watch, setError, formState: { errors, isSubmitting } } =
    useForm<ProgramForm>({ resolver: zodResolver(programSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    const today = todayIst();
    reset(program ? {
      title: program.title, description: program.description ?? '', category: program.category, mode: program.mode,
      trainerName: program.trainerName, location: program.location ?? '', startDate: program.startDate, endDate: program.endDate,
      capacity: program.capacity == null ? '' : String(program.capacity), allowSelfEnrol: program.allowSelfEnrol,
    } : {
      title: '', description: '', category: 1, mode: 1, trainerName: '', location: '',
      startDate: today, endDate: today, capacity: '', allowSelfEnrol: true,
    });
  }, [open, program, reset]);

  const mode = watch('mode');

  const onSubmit = async (v: ProgramForm) => {
    setFormError(null);
    try {
      if (program) {
        await svc.update(program.id, toInput(v));
        toast.success(TrainingMessages.Saved);
        await refresh();
        onOpenChange(false);
      } else {
        const created = await svc.create(toInput(v));
        toast.success(TrainingMessages.Created);
        await refresh();
        onOpenChange(false);
        router.push(`/app/training/${created.program.id}`);
      }
    } catch (e) {
      setFormError(applyServerErrors(e, setError, [...fields]));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} wide title={program ? 'Edit program' : 'New training program'}
      description={program ? undefined : 'It starts as a draft that only HR sees. Announce it when the details are final.'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="training-program" loading={isSubmitting}>{program ? 'Save' : 'Create draft'}</Button>
      </>}>
      <form id="training-program" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Program" htmlFor="tp-title" error={errors.title?.message}>
          <Input id="tp-title" placeholder="Excel for analysts" aria-invalid={!!errors.title} {...register('title')} />
        </Field>
        <Field label="What it covers" htmlFor="tp-desc" error={errors.description?.message} hint="Optional.">
          <Textarea id="tp-desc" rows={3} {...register('description')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Category" htmlFor="tp-cat" error={errors.category?.message}>
            <Select id="tp-cat" {...register('category', { valueAsNumber: true })}>
              {Object.entries(TrainingCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Held" htmlFor="tp-mode" error={errors.mode?.message}>
            <Select id="tp-mode" {...register('mode', { valueAsNumber: true })}>
              {Object.entries(TrainingMode).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Trainer" htmlFor="tp-trainer" error={errors.trainerName?.message} hint="A person or the training provider.">
            <Input id="tp-trainer" aria-invalid={!!errors.trainerName} {...register('trainerName')} />
          </Field>
          <Field label={mode === 2 ? 'Meeting link' : 'Where'} htmlFor="tp-loc" error={errors.location?.message} hint="Optional.">
            <Input id="tp-loc" placeholder={mode === 2 ? 'https://…' : 'Training room, 2nd floor'} {...register('location')} />
          </Field>
          <Field label="First day" htmlFor="tp-start" error={errors.startDate?.message}>
            <Input id="tp-start" type="date" aria-invalid={!!errors.startDate} {...register('startDate')} />
          </Field>
          <Field label="Last day" htmlFor="tp-end" error={errors.endDate?.message}>
            <Input id="tp-end" type="date" aria-invalid={!!errors.endDate} {...register('endDate')} />
          </Field>
          <Field label="Seats" htmlFor="tp-cap" error={errors.capacity?.message} hint="Leave empty for no limit.">
            <Input id="tp-cap" type="number" inputMode="numeric" min={1} max={1000} step={1} aria-invalid={!!errors.capacity} {...register('capacity')} />
          </Field>
        </div>
        <Checkbox id="tp-self" label="Employees can sign up themselves" hint="Until the first day, while seats are left. HR and managers can always nominate." {...register('allowSelfEnrol')} />
      </form>
    </Modal>
  );
}
