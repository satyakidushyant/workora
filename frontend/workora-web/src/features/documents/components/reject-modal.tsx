'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { DocumentMessages } from '@/features/documents/messages';
import { useRefreshDocuments } from '../hooks/useDocuments';
import { rejectSchema, type RejectForm } from '../schemas/document.schema';
import { documentService as svc } from '../services/document.service';
import type { DocumentRecord } from '../types';

/** HR sends a handed-in document back with what needs fixing. */
export function RejectModal({ document, open, onOpenChange }: { document: DocumentRecord | null; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshDocuments();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<RejectForm>({ resolver: zodResolver(rejectSchema) });

  useEffect(() => {
    if (open) { setFormError(null); reset({ reason: '' }); }
  }, [open, reset]);

  const onSubmit = async (v: RejectForm) => {
    if (!document) return;
    setFormError(null);
    try {
      await svc.reject(document.id, v.reason);
      toast.success(DocumentMessages.Rejected);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['reason']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`Send back ${document?.title ?? ''}`}
      description={`${document?.employeeName ?? 'The employee'} sees the reason and can upload a new file.`}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="document-reject" variant="danger" loading={isSubmitting}>Send back</Button>
      </>}>
      <form id="document-reject" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="What needs fixing" htmlFor="dr-reason" error={errors.reason?.message}>
          <Textarea id="dr-reason" rows={3} placeholder="The photo is blurred; upload a clear scan of both sides." aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}
