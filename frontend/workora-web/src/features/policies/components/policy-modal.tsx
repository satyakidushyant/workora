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
import { PolicyMessages } from '@/features/policies/messages';
import { useRefreshPolicies } from '../hooks/usePolicies';
import { policySchema, type PolicyForm } from '../schemas/policy.schema';
import { policyService as svc } from '../services/policy.service';
import { PolicyCategory, type PolicyCategoryCode, type PolicyDetail } from '../types';

const fields = ['title', 'category', 'summary', 'requiresAcknowledgment', 'content'] as const;

/** Creates a draft policy (with its first text), or changes a policy's details. */
export function PolicyModal({ policy, open, onOpenChange }: { policy: PolicyDetail | null; open: boolean; onOpenChange: (v: boolean) => void }) {
  const router = useRouter();
  const refresh = useRefreshPolicies();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<PolicyForm>({ resolver: zodResolver(policySchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(policy
      ? { title: policy.title, category: policy.category, summary: policy.summary ?? '', requiresAcknowledgment: policy.requiresAcknowledgment, content: '' }
      : { title: '', category: 1, summary: '', requiresAcknowledgment: true, content: '' });
  }, [open, policy, reset]);

  const onSubmit = async (v: PolicyForm) => {
    setFormError(null);
    const details = { title: v.title, category: v.category as PolicyCategoryCode, summary: v.summary || null, requiresAcknowledgment: v.requiresAcknowledgment };
    try {
      if (policy) {
        await svc.update(policy.id, details);
        toast.success(PolicyMessages.Saved);
        await refresh();
        onOpenChange(false);
      } else {
        const created = await svc.create({ ...details, content: v.content.trim() || null, effectiveDate: null });
        toast.success(PolicyMessages.Created);
        await refresh();
        onOpenChange(false);
        router.push(`/app/policies/${created.id}`);
      }
    } catch (e) {
      setFormError(applyServerErrors(e, setError, [...fields]));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} wide={!policy} title={policy ? 'Edit policy details' : 'New policy'}
      description={policy ? undefined : 'It starts as a draft that only HR sees. Attach a file or finish the text, then publish it.'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="policy-form" loading={isSubmitting}>{policy ? 'Save' : 'Create draft'}</Button>
      </>}>
      <form id="policy-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Title" htmlFor="pm-title" error={errors.title?.message}>
            <Input id="pm-title" placeholder="Leave policy" aria-invalid={!!errors.title} {...register('title')} />
          </Field>
          <Field label="Category" htmlFor="pm-cat" error={errors.category?.message}>
            <Select id="pm-cat" {...register('category', { valueAsNumber: true })}>
              {Object.entries(PolicyCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
        </div>
        <Field label="Summary" htmlFor="pm-summary" error={errors.summary?.message} hint="Optional. Shown in the list.">
          <Input id="pm-summary" placeholder="How much leave you get and how to apply" {...register('summary')} />
        </Field>
        {!policy && (
          <Field label="Policy text" htmlFor="pm-content" error={errors.content?.message} hint="Optional now. You can also attach a PDF or Word file to the draft.">
            <Textarea id="pm-content" rows={8} {...register('content')} />
          </Field>
        )}
        <Checkbox id="pm-ack" label="Employees acknowledge it" hint="Every employee is asked to confirm they read each published version." {...register('requiresAcknowledgment')} />
      </form>
    </Modal>
  );
}
