'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Copy, FileDown, Pencil, RefreshCw, Send, Undo2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { RecruitmentMessages } from '@/features/recruitment/messages';
import { linkExpiry, money } from '../format';
import { useRefreshRecruitment } from '../hooks/useRecruitment';
import { offerSchema, type OfferForm } from '../schemas/recruitment.schema';
import { recruitmentService as svc } from '../services/recruitment.service';
import type { Offer, OfferMove } from '../types';
import { OfferStatusBadge } from './badges';

/** Draft an offer for a candidate, or change the draft. */
export function OfferModal({ open, onOpenChange, candidateId, offer }: {
  open: boolean; onOpenChange: (v: boolean) => void; candidateId: number; offer?: Offer;
}) {
  const refresh = useRefreshRecruitment();
  const designations = useLookup('designations');
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<OfferForm>({ resolver: zodResolver(offerSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(offer
      ? { designationId: offer.designationId ?? 0, offeredSalary: offer.offeredSalary, joiningDate: offer.joiningDate, notes: offer.notes ?? '' }
      : { designationId: 0, offeredSalary: undefined as unknown as number, joiningDate: '', notes: '' });
  }, [open, offer, reset]);

  const onSubmit = async (v: OfferForm) => {
    setFormError(null);
    const input = { ...v, notes: v.notes || null };
    try {
      if (offer) await svc.updateOffer(offer.id, input);
      else await svc.draftOffer(candidateId, input);
      toast.success(offer ? RecruitmentMessages.OfferSaved : RecruitmentMessages.OfferDrafted);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['designationId', 'offeredSalary', 'joiningDate', 'notes']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={offer ? 'Edit offer' : 'Draft an offer'}
      description="Nothing reaches the candidate until you send it."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="offer-form" loading={isSubmitting}>{offer ? 'Save' : 'Save draft'}</Button>
      </>}>
      <form id="offer-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Designation" htmlFor="of-desig" error={errors.designationId?.message}>
          <Select id="of-desig" autoFocus aria-invalid={!!errors.designationId} {...register('designationId', { valueAsNumber: true })}>
            <option value={0}>Choose…</option>
            {(designations.data ?? []).map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Yearly salary" htmlFor="of-pay" error={errors.offeredSalary?.message}>
            <Input id="of-pay" type="number" min={1} aria-invalid={!!errors.offeredSalary} {...register('offeredSalary', { valueAsNumber: true })} />
          </Field>
          <Field label="Joining date" htmlFor="of-join" error={errors.joiningDate?.message}>
            <Input id="of-join" type="date" aria-invalid={!!errors.joiningDate} {...register('joiningDate')} />
          </Field>
        </div>
        <Field label="Anything else in the letter" htmlFor="of-notes" error={errors.notes?.message} hint="Joining bonus, probation, benefits. The candidate sees this.">
          <Textarea id="of-notes" rows={3} {...register('notes')} />
        </Field>
      </form>
    </Modal>
  );
}

/** Copy a value to the clipboard with a toast either way. */
async function copy(text: string) {
  try {
    await navigator.clipboard.writeText(text);
    toast.success(RecruitmentMessages.LinkCopied);
  } catch {
    toast.error(RecruitmentMessages.CopyFailed);
  }
}

/** The candidate's offers, newest first, with send, resend and withdraw. */
export function OfferList({ offers, candidateId }: { offers: Offer[]; candidateId: number }) {
  const refresh = useRefreshRecruitment();
  const [busy, setBusy] = useState<string | null>(null);
  const [editing, setEditing] = useState<Offer | null>(null);
  const [withdrawing, setWithdrawing] = useState<Offer | null>(null);
  const [link, setLink] = useState<{ offerId: number; url: string } | null>(null);

  const move = async (o: Offer, m: OfferMove) => {
    setBusy(`${o.id}-${m}`);
    try {
      const r = await svc.moveOffer(o.id, m);
      toast.success(m === 'send' ? RecruitmentMessages.OfferSent : m === 'resend' ? RecruitmentMessages.OfferResent : RecruitmentMessages.OfferWithdrawn);
      setLink(r.link ? { offerId: o.id, url: r.link } : null);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      if (m === 'withdraw') throw e;
    } finally {
      setBusy(null);
    }
  };

  const pdf = async (o: Offer) => {
    setBusy(`${o.id}-pdf`);
    try {
      await svc.offerPdf(o.id);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  if (offers.length === 0) return <p className="text-sm text-slate-500">No offer yet.</p>;

  return (
    <>
      <ul className="space-y-3">
        {offers.map((o) => {
          const expiry = o.status === 2 ? linkExpiry(o.linkExpiresAt) : null;
          return (
            <li key={o.id} className="rounded-lg border border-slate-200 p-3 text-sm dark:border-slate-800">
              <div className="flex flex-wrap items-start justify-between gap-2">
                <div>
                  <p className="flex items-center gap-2 font-medium text-slate-900 dark:text-slate-100">
                    {money(o.offeredSalary)} a year <OfferStatusBadge status={o.status} />
                  </p>
                  <p className="text-slate-500">{o.designationTitle ?? o.jobTitle} · joins {formatDate(o.joiningDate)}</p>
                  {expiry && <p className="text-xs text-slate-500">{expiry}</p>}
                  {o.status === 4 && o.declineReason && <p className="mt-1 text-slate-600 dark:text-slate-300">“{o.declineReason}”</p>}
                  {o.respondedAt && <p className="text-xs text-slate-500">Answered {formatDate(o.respondedAt)}</p>}
                </div>
                <div className="flex flex-wrap gap-2">
                  {o.actions.send && <Button size="sm" loading={busy === `${o.id}-send`} onClick={() => move(o, 'send')}><Send className="h-4 w-4" aria-hidden /> Send</Button>}
                  {o.actions.edit && <Button size="sm" variant="secondary" onClick={() => setEditing(o)}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>}
                  {o.actions.resend && <Button size="sm" variant="secondary" loading={busy === `${o.id}-resend`} onClick={() => move(o, 'resend')}><RefreshCw className="h-4 w-4" aria-hidden /> New link</Button>}
                  {o.actions.withdraw && <Button size="sm" variant="ghost" onClick={() => setWithdrawing(o)}><Undo2 className="h-4 w-4" aria-hidden /> Withdraw</Button>}
                  <Button size="sm" variant="ghost" loading={busy === `${o.id}-pdf`} onClick={() => pdf(o)}><FileDown className="h-4 w-4" aria-hidden /> PDF</Button>
                </div>
              </div>
              {o.notes && <p className="mt-2 whitespace-pre-line text-slate-600 dark:text-slate-300">{o.notes}</p>}
              {link?.offerId === o.id && (
                <div className="mt-3 rounded-lg border border-brand-200 bg-brand-50/60 p-3 dark:border-brand-900 dark:bg-brand-950/40">
                  <p className="mb-2 text-xs text-slate-600 dark:text-slate-300">
                    The candidate has been emailed this link. It is shown only now; pass it on yourself if the email does not arrive.
                  </p>
                  <div className="flex gap-2">
                    <Input readOnly aria-label="Offer link" value={link.url} onFocus={(e) => e.currentTarget.select()} />
                    <Button size="sm" variant="secondary" onClick={() => copy(link.url)}><Copy className="h-4 w-4" aria-hidden /> Copy</Button>
                  </div>
                </div>
              )}
            </li>
          );
        })}
      </ul>
      <OfferModal open={!!editing} onOpenChange={(v) => !v && setEditing(null)} candidateId={candidateId} offer={editing ?? undefined} />
      <ConfirmModal open={!!withdrawing} onOpenChange={(v) => !v && setWithdrawing(null)} danger
        title="Withdraw this offer?" confirmLabel="Withdraw offer"
        description="The link stops working and the candidate goes back to Interview. You can make a new offer later."
        onConfirm={() => (withdrawing ? move(withdrawing, 'withdraw') : Promise.resolve())} />
    </>
  );
}
