'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { coord, currentPosition } from '../geo';
import { useRefreshField } from '../hooks/useField';
import { FieldMessages as Msg } from '../messages';
import { fieldService as svc } from '../services/field.service';

const schema = z.object({
  clientName: z.string().trim().min(1, Msg.Required('client')).max(150),
  purpose: z.string().trim().min(1, Msg.Required('purpose')).max(250),
  address: z.string().trim().max(300).optional(),
});
type Form = z.infer<typeof schema>;

/** Check in at a client where the device is now. */
export function CheckInModal({ open, onOpenChange }: { open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshField();
  const [formError, setFormError] = useState<string | null>(null);
  const [locating, setLocating] = useState(false);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<Form>({ resolver: zodResolver(schema) });
  useEffect(() => { if (open) { setFormError(null); reset({ clientName: '', purpose: '', address: '' }); } }, [open, reset]);

  const onSubmit = async (v: Form) => {
    setFormError(null);
    let position;
    try {
      setLocating(true);
      position = await currentPosition();
    } catch (e) {
      setFormError((e as Error).message);
      return;
    } finally {
      setLocating(false);
    }
    try {
      await svc.checkIn({
        clientName: v.clientName, purpose: v.purpose, address: v.address || null,
        latitude: coord(position.latitude), longitude: coord(position.longitude),
        accuracyMeters: position.accuracy == null ? null : Math.min(100000, Math.round(position.accuracy)),
      });
      toast.success(Msg.CheckedIn);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['clientName', 'purpose', 'address']);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.CheckInTitle} description={Msg.CheckInHelp}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button type="submit" form="check-in-form" loading={isSubmitting}>{locating ? Msg.GettingLocation : Msg.CheckIn}</Button></>}>
      <form id="check-in-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label={Msg.Client} htmlFor="fv-client" error={errors.clientName?.message}>
          <Input id="fv-client" maxLength={150} autoComplete="organization" aria-invalid={!!errors.clientName} {...register('clientName')} />
        </Field>
        <Field label={Msg.Purpose} htmlFor="fv-purpose" error={errors.purpose?.message}>
          <Input id="fv-purpose" maxLength={250} aria-invalid={!!errors.purpose} {...register('purpose')} />
        </Field>
        <Field label={Msg.Address} htmlFor="fv-address" error={errors.address?.message}>
          <Input id="fv-address" maxLength={300} autoComplete="street-address" {...register('address')} />
        </Field>
      </form>
    </Modal>
  );
}
