'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Megaphone, Paperclip, Trash2, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { PolicyMessages } from '@/features/policies/messages';
import { POLICY_ACCEPT, policyFileProblem } from '../format';
import { useRefreshPolicies } from '../hooks/usePolicies';
import { draftSchema, type DraftForm } from '../schemas/policy.schema';
import { policyService as svc } from '../services/policy.service';
import type { PolicyDetail } from '../types';
import { PolicyFileLink } from './policy-text';

type Busy = 'file' | 'unfile' | null;

/** HR edits the draft version: text, what changed, effective date, file; then publishes or discards it. */
export function DraftEditor({ policy }: { policy: PolicyDetail }) {
  const draft = policy.draft!;
  const refresh = useRefreshPolicies();
  const fileInput = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState<Busy>(null);
  const [dialog, setDialog] = useState<'publish' | 'discard' | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, getValues, formState: { errors, isSubmitting, isDirty } } =
    useForm<DraftForm>({ resolver: zodResolver(draftSchema) });

  useEffect(() => {
    reset({ content: draft.content ?? '', changeNote: draft.changeNote ?? '', effectiveDate: draft.effectiveDate });
  }, [draft.id, draft.content, draft.changeNote, draft.effectiveDate, reset]);

  const toInput = (v: DraftForm) => ({ content: v.content.trim() || null, changeNote: v.changeNote || null, effectiveDate: v.effectiveDate || null });

  const save = async (v: DraftForm) => {
    setFormError(null);
    try {
      await svc.saveDraft(policy.id, toInput(v));
      toast.success(PolicyMessages.DraftSaved);
      await refresh();
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['content', 'changeNote', 'effectiveDate']));
    }
  };

  const run = async (what: Busy, fn: () => Promise<unknown>, message: string) => {
    setBusy(what);
    try {
      await fn();
      toast.success(message);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const attach = (file: File | undefined) => {
    if (fileInput.current) fileInput.current.value = '';
    if (!file) return;
    const problem = policyFileProblem(file);
    if (problem) { toast.error(problem); return; }
    void run('file', () => svc.attachFile(policy.id, file), PolicyMessages.FileAttached);
  };

  const first = policy.current == null;
  return (
    <Card>
      <CardHeader title={first ? 'Draft' : `Draft of version ${draft.number}`}
        description={first ? 'Only HR sees it until you publish it.' : `Version ${policy.current!.number} stays in force until you publish this one.`}
        actions={<div className="flex flex-wrap gap-2">
          {policy.actions.publish && <Button size="sm" onClick={() => setDialog('publish')}><Megaphone className="h-4 w-4" aria-hidden /> Publish</Button>}
          {policy.actions.discardDraft && <Button size="sm" variant="ghost" onClick={() => setDialog('discard')}><Trash2 className="h-4 w-4" aria-hidden /> Discard</Button>}
        </div>} />
      <CardBody>
        <form className="space-y-4" onSubmit={handleSubmit(save)} noValidate>
          {formError && <Alert tone="danger" title={formError} />}
          <Field label="Policy text" htmlFor="pd-content" error={errors.content?.message}>
            <Textarea id="pd-content" rows={14} {...register('content')} />
          </Field>
          <div className="grid gap-4 sm:grid-cols-2">
            {!first && (
              <Field label="What changed" htmlFor="pd-note" error={errors.changeNote?.message} hint="Shown to employees with the new version.">
                <Input id="pd-note" placeholder="Two more days of paid leave" {...register('changeNote')} />
              </Field>
            )}
            <Field label="Takes effect on" htmlFor="pd-date" error={errors.effectiveDate?.message}>
              <Input id="pd-date" type="date" {...register('effectiveDate')} />
            </Field>
          </div>
          <div className="flex flex-wrap items-center gap-3">
            <span className="text-sm text-slate-500">File:</span>
            {draft.fileName
              ? <>
                  <PolicyFileLink versionId={draft.id} fileName={draft.fileName} fileSizeBytes={draft.fileSizeBytes} />
                  <Button size="sm" variant="ghost" loading={busy === 'unfile'} aria-label="Remove the file"
                    onClick={() => void run('unfile', () => svc.removeFile(policy.id), PolicyMessages.FileRemoved)}><X className="h-4 w-4" aria-hidden /></Button>
                </>
              : <span className="text-sm text-slate-500">none</span>}
            <input ref={fileInput} type="file" accept={POLICY_ACCEPT} className="sr-only" aria-label="Attach a file" onChange={(e) => attach(e.target.files?.[0])} />
            <Button size="sm" variant="secondary" loading={busy === 'file'} onClick={() => fileInput.current?.click()}>
              <Paperclip className="h-4 w-4" aria-hidden /> {draft.fileName ? 'Replace file' : 'Attach PDF or Word'}
            </Button>
          </div>
          <div className="flex justify-end">
            <Button type="submit" variant="secondary" loading={isSubmitting} disabled={!isDirty}>Save draft</Button>
          </div>
        </form>
      </CardBody>

      <ConfirmModal open={dialog === 'publish'} onOpenChange={(v) => setDialog(v ? 'publish' : null)}
        title={first ? `Publish ${policy.title}?` : `Publish version ${draft.number}?`}
        description={policy.requiresAcknowledgment
          ? `Every employee sees it and is asked to acknowledge${first ? ' it' : ' the new version, even if they acknowledged an earlier one'}.`
          : 'Every employee sees it.'}
        confirmLabel="Publish"
        onConfirm={async () => {
          try {
            // Unsaved edits are published too.
            if (isDirty) await svc.saveDraft(policy.id, toInput(getValues()));
            await svc.publish(policy.id);
            toast.success(PolicyMessages.Published);
            await refresh();
          } catch (e) {
            toast.error(ApiError.from(e).message);
            throw e;
          }
        }} />
      <ConfirmModal open={dialog === 'discard'} onOpenChange={(v) => setDialog(v ? 'discard' : null)} danger
        title={`Discard the draft of version ${draft.number}?`} description={`Version ${policy.current?.number ?? ''} stays in force.`} confirmLabel="Discard"
        onConfirm={async () => {
          try {
            await svc.discardDraft(policy.id);
            toast.success(PolicyMessages.Discarded);
            await refresh();
          } catch (e) {
            toast.error(ApiError.from(e).message);
            throw e;
          }
        }} />
    </Card>
  );
}
