'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { localToday } from '@/lib/dates';
import { useAssetCategories, useRefreshAssets } from '../hooks/useAssets';
import { assetSchema, type AssetForm } from '../schemas/asset.schema';
import { assetsService as svc } from '../services/assets.service';
import type { Asset, AssetDetail } from '../types';
import { AssetMessages } from '@/features/assets/messages';

const fields = ['name', 'assetTag', 'category', 'serialNumber', 'purchaseCost', 'purchaseDate', 'notes'] as const;
const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
const SUGGESTED = ['Laptop', 'Desktop', 'Monitor', 'Phone', 'Tablet', 'Headset', 'Vehicle', 'Furniture'];

/** Register an asset, or change one when `editing` is given. */
export function AssetFormModal({ open, onOpenChange, editing, onSaved }: {
  open: boolean; onOpenChange: (v: boolean) => void; editing?: Asset | null; onSaved?: (d: AssetDetail) => void;
}) {
  const refresh = useRefreshAssets();
  const { data: used } = useAssetCategories(open);
  const categories = Array.from(new Set([...(used ?? []), ...SUGGESTED])).sort();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<AssetForm>({ resolver: zodResolver(assetSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing ? {
      name: editing.name, assetTag: editing.assetTag, category: editing.category, serialNumber: editing.serialNumber ?? '',
      purchaseCost: editing.purchaseCost ?? undefined, purchaseDate: editing.purchaseDate ?? '', notes: editing.notes ?? '',
    } : { name: '', assetTag: '', category: '', serialNumber: '', purchaseCost: undefined, purchaseDate: '', notes: '' });
  }, [open, editing, reset]);

  const onSubmit = async (v: AssetForm) => {
    setFormError(null);
    try {
      const saved = editing ? await svc.update(editing.id, v) : await svc.create(v);
      toast.success(editing ? AssetMessages.AssetUpdated : AssetMessages.AssetAdded);
      await refresh();
      onOpenChange(false);
      onSaved?.(saved);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={editing ? `Edit ${editing.assetTag}` : 'Add asset'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="asset-form" loading={isSubmitting}>{editing ? 'Save' : 'Add asset'}</Button>
      </>}>
      <form id="asset-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Name" htmlFor="as-name" error={errors.name?.message}>
            <Input id="as-name" placeholder="MacBook Pro 14" aria-invalid={!!errors.name} {...register('name')} />
          </Field>
          <Field label="Asset tag" htmlFor="as-tag" error={errors.assetTag?.message} hint="The label on the asset, e.g. LAP-001.">
            <Input id="as-tag" className="uppercase" aria-invalid={!!errors.assetTag} {...register('assetTag')} />
          </Field>
          <Field label="Category" htmlFor="as-cat" error={errors.category?.message}>
            <Input id="as-cat" list="as-cat-list" aria-invalid={!!errors.category} {...register('category')} />
            <datalist id="as-cat-list">{categories.map((c) => <option key={c} value={c} />)}</datalist>
          </Field>
          <Field label="Serial number" htmlFor="as-serial" error={errors.serialNumber?.message}>
            <Input id="as-serial" aria-invalid={!!errors.serialNumber} {...register('serialNumber')} />
          </Field>
          <Field label="Purchase cost" htmlFor="as-cost" error={errors.purchaseCost?.message}>
            <Input id="as-cost" type="number" min={0} step="0.01" aria-invalid={!!errors.purchaseCost} {...register('purchaseCost', num)} />
          </Field>
          <Field label="Purchase date" htmlFor="as-date" error={errors.purchaseDate?.message}>
            <Input id="as-date" type="date" max={localToday()} aria-invalid={!!errors.purchaseDate} {...register('purchaseDate')} />
          </Field>
        </div>
        <Field label="Notes" htmlFor="as-notes" error={errors.notes?.message} hint="Warranty, configuration, anything worth knowing.">
          <Textarea id="as-notes" rows={2} aria-invalid={!!errors.notes} {...register('notes')} />
        </Field>
      </form>
    </Modal>
  );
}
