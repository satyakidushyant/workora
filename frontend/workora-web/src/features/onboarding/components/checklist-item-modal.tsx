'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { OnboardingMessages } from '@/features/onboarding/messages';
import { dueDaysLabel } from '../format';
import { useRefreshOnboarding } from '../hooks/useOnboarding';
import { checklistItemSchema, type ChecklistItemForm } from '../schemas/onboarding.schema';
import { onboardingService as svc } from '../services/onboarding.service';
import { OnboardingDocument, OnboardingOwner, type ChecklistItem, type ChecklistItemInput, type OnboardingDocumentCode, type OnboardingOwnerCode } from '../types';

const blank: ChecklistItemForm = { title: '', description: '', owner: 1, isMandatory: true, dueDays: 0, documentType: 0 };

export function toInput(v: ChecklistItemForm): ChecklistItemInput {
  return {
    title: v.title, description: v.description || null, owner: v.owner as OnboardingOwnerCode, isMandatory: v.isMandatory, dueDays: v.dueDays,
    documentType: v.documentType ? (v.documentType as OnboardingDocumentCode) : null,
  };
}

/** Adds an item to the company checklist, or changes one. */
export function ChecklistItemModal({ item, open, onOpenChange }: { item: ChecklistItem | null; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshOnboarding();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, watch, setError, formState: { errors, isSubmitting } } =
    useForm<ChecklistItemForm>({ resolver: zodResolver(checklistItemSchema), defaultValues: blank });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(item ? {
      title: item.title, description: item.description ?? '', owner: item.owner, isMandatory: item.isMandatory,
      dueDays: item.dueDays, documentType: item.documentType ?? 0,
    } : blank);
  }, [open, item, reset]);

  const dueDays = watch('dueDays');
  const owner = watch('owner');

  const onSubmit = async (v: ChecklistItemForm) => {
    setFormError(null);
    try {
      if (item) await svc.updateChecklistItem(item.id, toInput(v));
      else await svc.addChecklistItem(toInput(v));
      toast.success(item ? OnboardingMessages.ItemSaved : OnboardingMessages.ItemAdded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['title', 'description', 'owner', 'isMandatory', 'dueDays', 'documentType']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={item ? 'Edit checklist item' : 'Add checklist item'}
      description="Every onboarding started after this gets the item. Onboardings already running keep their own list."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="checklist-item" loading={isSubmitting}>{item ? 'Save' : 'Add'}</Button>
      </>}>
      <form id="checklist-item" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="What needs doing" htmlFor="ci-title" error={errors.title?.message}>
          <Input id="ci-title" placeholder="Hand in your PAN card" aria-invalid={!!errors.title} {...register('title')} />
        </Field>
        <Field label="Details" htmlFor="ci-desc" error={errors.description?.message} hint="Optional. Shown under the item.">
          <Textarea id="ci-desc" rows={2} {...register('description')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Who does it" htmlFor="ci-owner" error={errors.owner?.message}>
            <Select id="ci-owner" {...register('owner', { valueAsNumber: true })}>
              {Object.entries(OnboardingOwner).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Due (days from joining)" htmlFor="ci-due" error={errors.dueDays?.message}
            hint={Number.isInteger(dueDays) ? dueDaysLabel(dueDays) : 'Negative is before joining'}>
            <Input id="ci-due" type="number" min={-30} max={90} step={1} aria-invalid={!!errors.dueDays} {...register('dueDays', { valueAsNumber: true })} />
          </Field>
        </div>
        <Field label="Document to hand in" htmlFor="ci-doc" error={errors.documentType?.message}
          hint={owner === 5 ? 'The new joiner uploads it; HR checks it.' : 'Documents are usually handed in by the employee.'}>
          <Select id="ci-doc" {...register('documentType', { valueAsNumber: true })}>
            <option value={0}>No document</option>
            {Object.entries(OnboardingDocument).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
          </Select>
        </Field>
        <Checkbox id="ci-mand" label="Must be done" hint="Items that are not a must can be marked as not needed." {...register('isMandatory')} />
      </form>
    </Modal>
  );
}
