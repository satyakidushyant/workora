'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { localToday } from '@/lib/dates';
import { AssetMessages } from '@/features/assets/messages';
import { useRefreshAssets } from '../hooks/useAssets';
import { repairedSchema, sendToRepairSchema, type RepairedForm, type SendToRepairForm } from '../schemas/asset.schema';
import { assetsService as svc } from '../services/assets.service';
import type { Asset, AssetRepair } from '../types';

type Props = { asset: Asset; open: boolean; onOpenChange: (v: boolean) => void };
const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
const sendFields = ['sentDate', 'issue', 'vendor'] as const;
const backFields = ['returnedDate', 'vendor', 'cost', 'notes'] as const;

/** Send an available asset for repair or maintenance, saying what is wrong and who repairs it. */
export function SendToRepairModal({ asset, open, onOpenChange, earliest }: Props & { earliest?: string | null }) {
  const refresh = useRefreshAssets();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<SendToRepairForm>({ resolver: zodResolver(sendToRepairSchema) });

  useEffect(() => {
    if (open) { reset({ sentDate: localToday(), issue: '', vendor: '' }); setFormError(null); }
  }, [open, reset]);

  const onSubmit = async (v: SendToRepairForm) => {
    setFormError(null);
    try {
      await svc.sendToRepair(asset.id, v);
      toast.success(AssetMessages.SentForRepair);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, sendFields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`Send ${asset.assetTag} for repair`} description={asset.name}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="send-repair" loading={isSubmitting}>Send for repair</Button>
      </>}>
      <form id="send-repair" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Sent on" htmlFor="sr-date" error={errors.sentDate?.message}>
          <Input id="sr-date" type="date" className="sm:w-48" max={localToday()} min={earliest ?? undefined} aria-invalid={!!errors.sentDate} {...register('sentDate')} />
        </Field>
        <Field label="What is wrong?" htmlFor="sr-issue" error={errors.issue?.message}>
          <Textarea id="sr-issue" rows={2} aria-invalid={!!errors.issue} {...register('issue')} />
        </Field>
        <Field label="Repaired by" htmlFor="sr-vendor" hint="Vendor, service centre or in-house team. Optional." error={errors.vendor?.message}>
          <Input id="sr-vendor" aria-invalid={!!errors.vendor} {...register('vendor')} />
        </Field>
      </form>
    </Modal>
  );
}

/** Bring an asset back from repair into stock, with what it cost. */
export function RepairedModal({ asset, open, onOpenChange, repair }: Props & { repair?: AssetRepair }) {
  const refresh = useRefreshAssets();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<RepairedForm>({ resolver: zodResolver(repairedSchema) });

  useEffect(() => {
    if (open) { reset({ returnedDate: localToday(), vendor: repair?.vendor ?? '', cost: undefined, notes: '' }); setFormError(null); }
  }, [open, reset, repair]);

  const onSubmit = async (v: RepairedForm) => {
    setFormError(null);
    try {
      await svc.repaired(asset.id, v);
      toast.success(AssetMessages.BackFromRepair);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, backFields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`${asset.assetTag} back from repair`}
      description={repair ? `Sent on ${formatDate(repair.sentDate)}: ${repair.issue}` : asset.name}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="back-repair" loading={isSubmitting}>Back in stock</Button>
      </>}>
      <form id="back-repair" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Back on" htmlFor="rb-date" error={errors.returnedDate?.message}>
            <Input id="rb-date" type="date" max={localToday()} min={repair?.sentDate} aria-invalid={!!errors.returnedDate} {...register('returnedDate')} />
          </Field>
          <Field label="Cost" htmlFor="rb-cost" hint="Optional." error={errors.cost?.message}>
            <Input id="rb-cost" type="number" min={0} step="0.01" aria-invalid={!!errors.cost} {...register('cost', num)} />
          </Field>
        </div>
        <Field label="Repaired by" htmlFor="rb-vendor" error={errors.vendor?.message}>
          <Input id="rb-vendor" aria-invalid={!!errors.vendor} {...register('vendor')} />
        </Field>
        <Field label="What was done" htmlFor="rb-notes" error={errors.notes?.message}>
          <Textarea id="rb-notes" rows={2} aria-invalid={!!errors.notes} {...register('notes')} />
        </Field>
      </form>
    </Modal>
  );
}
