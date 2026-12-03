'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { localToday } from '@/lib/dates';
import { useRefreshAssets } from '../hooks/useAssets';
import { returnSchema, type ReturnForm } from '../schemas/asset.schema';
import { assetsService as svc } from '../services/assets.service';
import type { Asset } from '../types';
import { AssetMessages } from '@/features/assets/messages';

const fields = ['returnedDate', 'condition'] as const;

/** Take an asset back from its holder, optionally straight to repair. */
export function ReturnAssetModal({ asset, open, onOpenChange }: { asset: Asset; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshAssets();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<ReturnForm>({ resolver: zodResolver(returnSchema) });
  const needsRepair = watch('needsRepair');

  useEffect(() => {
    if (open) { reset({ returnedDate: localToday(), condition: '', needsRepair: false }); setFormError(null); }
  }, [open, reset]);

  const onSubmit = async (v: ReturnForm) => {
    setFormError(null);
    try {
      await svc.takeBack(asset.id, v);
      toast.success(v.needsRepair ? AssetMessages.AssetTakenBackAndSent : AssetMessages.AssetTakenBack);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`Take back ${asset.assetTag}`}
      description={asset.holder ? `From ${asset.holder.employeeName}` : asset.name}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="return-asset" loading={isSubmitting}>Take back</Button>
      </>}>
      <form id="return-asset" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Returned on" htmlFor="ra-date" error={errors.returnedDate?.message}>
          <Input id="ra-date" type="date" className="sm:w-48" max={localToday()} min={asset.holder?.since} aria-invalid={!!errors.returnedDate} {...register('returnedDate')} />
        </Field>
        <Checkbox id="ra-repair" label="Needs repair" hint="The asset goes to repair instead of back into stock." {...register('needsRepair')} />
        <Field label={needsRepair ? 'What needs repairing?' : 'Condition'} htmlFor="ra-cond" error={errors.condition?.message}>
          <Textarea id="ra-cond" rows={2} aria-invalid={!!errors.condition} {...register('condition')} />
        </Field>
      </form>
    </Modal>
  );
}
