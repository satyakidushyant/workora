'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Check, FileDown, X } from 'lucide-react';
import { useSearchParams } from 'next/navigation';
import { useCallback, useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { EmploymentType } from '@/features/employees/types';
import { RecruitmentMessages } from '@/features/recruitment/messages';
import { money } from '../format';
import { declineSchema, type DeclineForm } from '../schemas/recruitment.schema';
import { offerLetterService as svc } from '../services/recruitment.service';
import type { OfferLetter } from '../types';

/** What the candidate is told about where the offer stands. */
function standing(l: OfferLetter): { tone: 'info' | 'warning' | 'danger'; title: string } | null {
  if (l.canRespond) return null;
  switch (l.status) {
    case 3: return { tone: 'info', title: `You accepted this offer${l.respondedAt ? ` on ${formatDate(l.respondedAt)}` : ''}. ${l.companyName} will be in touch about joining.` };
    case 4: return { tone: 'warning', title: `You declined this offer${l.respondedAt ? ` on ${formatDate(l.respondedAt)}` : ''}.` };
    case 5: return { tone: 'danger', title: `${l.companyName} has withdrawn this offer.` };
    case 6: return { tone: 'danger', title: `This link expired on ${formatDate(l.linkExpiresAt)}. Ask ${l.companyName} to send a new one.` };
    default: return { tone: 'danger', title: 'This offer can no longer be answered.' };
  }
}

/** The PDF is there while the link is valid and the offer stands. */
function canDownload(l: OfferLetter) {
  return l.status !== 5 && l.status !== 6 && !!l.linkExpiresAt && new Date(l.linkExpiresAt).getTime() > Date.now();
}

/** The candidate's offer letter: no sign-in, the token in the link is the key. Prints as a plain letter. */
export function OfferLetterPage() {
  const token = useSearchParams().get('token')?.trim() ?? '';
  const [letter, setLetter] = useState<OfferLetter | null>(null);
  const [error, setError] = useState<string | null>(token ? null : RecruitmentMessages.NoOfferToken);
  const [done, setDone] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [declining, setDeclining] = useState(false);
  const [saving, setSaving] = useState(false);

  const load = useCallback(async () => {
    if (!token) return;
    try {
      setLetter(await svc.view(token));
    } catch (e) {
      setError(ApiError.from(e).message);
    }
  }, [token]);
  useEffect(() => { void load(); }, [load]);

  const accept = async () => {
    setBusy(true);
    try {
      setLetter(await svc.accept(token));
      setDone(RecruitmentMessages.OfferAccepted);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  const download = async () => {
    setSaving(true);
    try {
      await svc.pdf(token);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setSaving(false);
    }
  };

  if (error && !letter) return <Shell><Alert tone="danger" title={error} /></Shell>;
  if (!letter) return <Shell><Skeleton className="h-96" /></Shell>;

  const l = letter;
  const note = standing(l);

  return (
    <Shell>
      {done && <div className="mb-4 print:hidden"><Alert tone="info" title={done} /></div>}
      {error && <div className="mb-4 print:hidden"><Alert tone="danger" title={error} /></div>}
      {!done && note && <div className="mb-4 print:hidden"><Alert tone={note.tone} title={note.title} /></div>}

      <article className="rounded-lg border border-slate-200 bg-white p-8 text-sm leading-relaxed text-slate-800 shadow-sm print:border-0 print:p-0 print:shadow-none dark:border-slate-800 dark:bg-slate-900 dark:text-slate-200">
        <header className="mb-8 flex items-start justify-between gap-4">
          <div>
            <p className="text-lg font-semibold text-slate-900 dark:text-slate-100">{l.companyName}</p>
            <p className="text-slate-500">Offer of employment</p>
          </div>
          <p className="text-right text-slate-500">{formatDate(l.sentAt)}</p>
        </header>
        <p className="mb-4">Dear {l.candidateName},</p>
        <p className="mb-4">
          We are pleased to offer you the position of <strong>{l.designationTitle ?? l.jobTitle}</strong> in our {l.departmentName} team at {l.location},
          on a {EmploymentType[l.employmentType].toLowerCase()} basis.
        </p>
        <dl className="mb-4 grid grid-cols-[auto_1fr] gap-x-6 gap-y-1 rounded-lg bg-slate-50 p-4 dark:bg-slate-800/60 print:bg-transparent print:p-0">
          <dt className="text-slate-500">Position</dt><dd>{l.designationTitle ?? l.jobTitle}</dd>
          <dt className="text-slate-500">Yearly salary</dt><dd className="font-medium">{money(l.offeredSalary, l.currency)}</dd>
          <dt className="text-slate-500">Joining date</dt><dd>{formatDate(l.joiningDate)}</dd>
          <dt className="text-slate-500">Location</dt><dd>{l.location}</dd>
        </dl>
        {l.notes && <p className="mb-4 whitespace-pre-line">{l.notes}</p>}
        <p className="mb-4">
          {l.canRespond
            ? <>Please let us know your decision by {formatDate(l.linkExpiresAt)} using the buttons below.</>
            : <>This letter is kept for your records.</>}
        </p>
        <p>Yours sincerely,<br />{l.companyName}</p>
      </article>

      <div className="mt-6 flex flex-wrap justify-end gap-2 print:hidden">
        {canDownload(l) && <Button variant="ghost" loading={saving} onClick={download}><FileDown className="h-4 w-4" aria-hidden /> Download PDF</Button>}
        {l.canRespond && <>
          <Button variant="secondary" onClick={() => setDeclining(true)}><X className="h-4 w-4" aria-hidden /> Decline</Button>
          <Button loading={busy} onClick={accept}><Check className="h-4 w-4" aria-hidden /> Accept offer</Button>
        </>}
      </div>
      <DeclineModal open={declining} onOpenChange={setDeclining} token={token}
        onDeclined={(next) => { setLetter(next); setDone(RecruitmentMessages.OfferDeclined); setError(null); }} />
    </Shell>
  );
}

function DeclineModal({ open, onOpenChange, token, onDeclined }: {
  open: boolean; onOpenChange: (v: boolean) => void; token: string; onDeclined: (l: OfferLetter) => void;
}) {
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<DeclineForm>({ resolver: zodResolver(declineSchema) });
  useEffect(() => { if (open) { setFormError(null); reset({ reason: '' }); } }, [open, reset]);

  const onSubmit = async (v: DeclineForm) => {
    setFormError(null);
    try {
      onDeclined(await svc.decline(token, v.reason));
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Decline this offer?" description="This cannot be undone from this link."
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Back</Button>
        <Button type="submit" form="decline-form" variant="danger" loading={isSubmitting}>Decline offer</Button>
      </>}>
      <form id="decline-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Would you like to tell us why? (optional)" htmlFor="dc-reason" error={errors.reason?.message}>
          <Textarea id="dc-reason" rows={3} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}

function Shell({ children }: { children: React.ReactNode }) {
  return <main className="mx-auto min-h-screen max-w-2xl px-4 py-10 print:max-w-none print:py-0">{children}</main>;
}
