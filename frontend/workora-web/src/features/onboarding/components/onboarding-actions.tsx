'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Ban, Plus } from 'lucide-react';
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
import { todayIst } from '../format';
import { useRefreshOnboarding } from '../hooks/useOnboarding';
import { extraItemSchema, type ExtraItemForm } from '../schemas/onboarding.schema';
import { onboardingService as svc } from '../services/onboarding.service';
import { OnboardingDocument, OnboardingOwner, type OnboardingDetail, type OnboardingDocumentCode, type OnboardingOwnerCode } from '../types';
import { ReasonModal } from './reason-modal';

/** Add an item to this onboarding only, or cancel it. */
export function OnboardingActionButtons({ detail }: { detail: OnboardingDetail }) {
  const refresh = useRefreshOnboarding();
  const [dialog, setDialog] = useState<'add' | 'cancel' | null>(null);
  const a = detail.actions;
  const close = (v: boolean) => !v && setDialog(null);
  if (!a.addItem && !a.cancel) return null;

  const cancel = async (reason: string) => {
    await svc.cancel(detail.onboarding.id, reason);
    toast.success(OnboardingMessages.Cancelled);
    await refresh();
  };

  return (
    <div className="flex flex-wrap gap-2">
      {a.addItem && <Button variant="secondary" onClick={() => setDialog('add')}><Plus className="h-4 w-4" aria-hidden /> Add item</Button>}
      {a.cancel && <Button variant="ghost" onClick={() => setDialog('cancel')}><Ban className="h-4 w-4" aria-hidden /> Cancel onboarding</Button>}
      <ExtraItemModal onboardingId={detail.onboarding.id} open={dialog === 'add'} onOpenChange={close} />
      <ReasonModal open={dialog === 'cancel'} onOpenChange={close} danger
        title="Cancel this onboarding?" description={`Use this when ${detail.onboarding.employeeName} is not joining after all. Handed-in documents are kept. A new onboarding can be started later.`}
        label="Reason" confirmLabel="Cancel onboarding" onSubmit={cancel} />
    </div>
  );
}

function ExtraItemModal({ onboardingId, open, onOpenChange }: { onboardingId: number; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshOnboarding();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<ExtraItemForm>({ resolver: zodResolver(extraItemSchema) });

  useEffect(() => {
    if (open) { reset({ title: '', description: '', owner: 1, isMandatory: true, dueDate: todayIst(), documentType: 0 }); setFormError(null); }
  }, [open, reset]);

  const onSubmit = async (v: ExtraItemForm) => {
    setFormError(null);
    try {
      await svc.addItem(onboardingId, {
        title: v.title, description: v.description || null, owner: v.owner as OnboardingOwnerCode, isMandatory: v.isMandatory, dueDate: v.dueDate,
        documentType: v.documentType ? (v.documentType as OnboardingDocumentCode) : null,
      });
      toast.success(OnboardingMessages.ExtraAdded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['title', 'description', 'owner', 'isMandatory', 'dueDate', 'documentType']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Add item" description="Only for this new joiner. The company checklist stays as it is."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="extra-item" loading={isSubmitting}>Add</Button>
      </>}>
      <form id="extra-item" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="What needs doing" htmlFor="ei-title" error={errors.title?.message}>
          <Input id="ei-title" aria-invalid={!!errors.title} {...register('title')} />
        </Field>
        <Field label="Details" htmlFor="ei-desc" error={errors.description?.message} hint="Optional.">
          <Textarea id="ei-desc" rows={2} {...register('description')} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Who does it" htmlFor="ei-owner" error={errors.owner?.message}>
            <Select id="ei-owner" {...register('owner', { valueAsNumber: true })}>
              {Object.entries(OnboardingOwner).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Due date" htmlFor="ei-due" error={errors.dueDate?.message}>
            <Input id="ei-due" type="date" aria-invalid={!!errors.dueDate} {...register('dueDate')} />
          </Field>
        </div>
        <Field label="Document to hand in" htmlFor="ei-doc" error={errors.documentType?.message}>
          <Select id="ei-doc" {...register('documentType', { valueAsNumber: true })}>
            <option value={0}>No document</option>
            {Object.entries(OnboardingDocument).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
          </Select>
        </Field>
        <Checkbox id="ei-mand" label="Must be done" {...register('isMandatory')} />
      </form>
    </Modal>
  );
}
