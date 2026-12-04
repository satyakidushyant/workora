'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { DocumentMessages } from '@/features/documents/messages';
import { DOCUMENT_ACCEPT, fileProblem, fileSizeLabel } from '../format';
import { useRefreshDocuments } from '../hooks/useDocuments';
import { documentSchema, type DocumentForm } from '../schemas/document.schema';
import { documentService as svc } from '../services/document.service';
import { DocumentCategory, type DocumentCategoryCode, type DocumentInput, type DocumentRecord } from '../types';

const fields = ['employeeId', 'title', 'category', 'issueDate', 'expiryDate', 'isShared'] as const;

function toInput(v: DocumentForm): DocumentInput {
  return {
    title: v.title, category: v.category as DocumentCategoryCode, issueDate: v.issueDate || null, expiryDate: v.expiryDate || null,
    isShared: v.owner === 'company' && v.isShared,
  };
}

/**
 * Uploads a document, or changes the details of one.
 * Uploading: <paramref name="employeeId"/> fixes whose it is (My documents, a profile); without it HR chooses an employee or the company.
 */
export function DocumentModal({ document, employeeId, self, open, onOpenChange }: {
  document: DocumentRecord | null;
  employeeId?: number;
  /** The employee hands in their own document: it waits for HR. */
  self?: boolean;
  open: boolean;
  onOpenChange: (v: boolean) => void;
}) {
  const refresh = useRefreshDocuments();
  const [formError, setFormError] = useState<string | null>(null);
  const [file, setFile] = useState<File | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);
  const editing = document != null;
  const chooseOwner = !editing && employeeId === undefined;
  const { control, register, handleSubmit, reset, watch, setError, formState: { errors, isSubmitting } } =
    useForm<DocumentForm>({ resolver: zodResolver(documentSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    setFile(null);
    setFileError(null);
    reset(document ? {
      owner: document.employeeId == null ? 'company' : 'employee', employeeId: document.employeeId, title: document.title, category: document.category,
      issueDate: document.issueDate ?? '', expiryDate: document.expiryDate ?? '', isShared: document.isShared,
    } : {
      owner: 'employee', employeeId: employeeId ?? null, title: '', category: 13, issueDate: '', expiryDate: '', isShared: true,
    });
  }, [open, document, employeeId, reset]);

  const owner = watch('owner');

  const onSubmit = async (v: DocumentForm) => {
    setFormError(null);
    if (!editing) {
      const problem = fileProblem(file);
      setFileError(problem);
      if (problem) return;
    }
    try {
      if (document) {
        await svc.update(document.id, toInput(v));
        toast.success(DocumentMessages.Saved);
      } else {
        await svc.upload({ ...toInput(v), employeeId: v.owner === 'employee' ? v.employeeId : null }, file!);
        toast.success(self ? DocumentMessages.HandedIn : DocumentMessages.Uploaded);
      }
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, [...fields]));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={editing ? 'Edit document' : self ? 'Hand in a document' : 'Upload a document'}
      description={self && !editing ? 'HR checks it and verifies it, or sends it back with a reason.'
        : editing && self ? 'Your change goes back to HR for a check.' : undefined}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="document-form" loading={isSubmitting}>{editing ? 'Save' : 'Upload'}</Button>
      </>}>
      <form id="document-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        {chooseOwner && (
          <Controller control={control} name="owner" render={({ field }) => (
            <fieldset className="space-y-2">
              <legend className="mb-1 text-sm font-medium text-slate-700 dark:text-slate-300">Whose document</legend>
              {[{ v: 'employee', l: 'An employee’s' }, { v: 'company', l: 'The company’s' }].map((o) => (
                <label key={o.v} className="flex items-center gap-2 text-sm">
                  <input type="radio" name="dm-owner" className="h-4 w-4" checked={field.value === o.v} onChange={() => field.onChange(o.v)} /> {o.l}
                </label>
              ))}
            </fieldset>
          )} />
        )}
        {chooseOwner && owner === 'employee' && (
          <Field label="Employee" htmlFor="dm-emp" error={errors.employeeId?.message}>
            <Controller control={control} name="employeeId" render={({ field }) => (
              <EmployeePicker id="dm-emp" value={field.value ?? null} onChange={field.onChange} invalid={!!errors.employeeId} />
            )} />
          </Field>
        )}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Title" htmlFor="dm-title" error={errors.title?.message}>
            <Input id="dm-title" placeholder={owner === 'company' ? 'GST registration' : 'PAN card'} aria-invalid={!!errors.title} {...register('title')} />
          </Field>
          <Field label="What it is" htmlFor="dm-cat" error={errors.category?.message}>
            <Select id="dm-cat" aria-invalid={!!errors.category} {...register('category', { valueAsNumber: true })}>
              {Object.entries(DocumentCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Issued on" htmlFor="dm-issue" error={errors.issueDate?.message} hint="Optional.">
            <Input id="dm-issue" type="date" {...register('issueDate')} />
          </Field>
          <Field label="Expires on" htmlFor="dm-expiry" error={errors.expiryDate?.message} hint="Optional. HR sees it in Expiring soon 30 days before.">
            <Input id="dm-expiry" type="date" aria-invalid={!!errors.expiryDate} {...register('expiryDate')} />
          </Field>
        </div>
        {owner === 'company' && (
          <Checkbox id="dm-shared" label="Every employee can see it" hint="For policies, holiday lists and forms. Leave it off for registrations and contracts only HR should see."
            {...register('isShared')} />
        )}
        {!editing && (
          <Field label="File" htmlFor="dm-file" error={fileError ?? undefined} hint={file ? `${file.name} · ${fileSizeLabel(file.size)}` : 'PDF, JPG, PNG, WEBP or Word, up to 10 MB.'}>
            <Input id="dm-file" type="file" accept={DOCUMENT_ACCEPT} aria-invalid={!!fileError}
              onChange={(e) => { const f = e.target.files?.[0] ?? null; setFile(f); setFileError(f ? fileProblem(f) : null); }} />
          </Field>
        )}
      </form>
    </Modal>
  );
}
