'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { CalendarPlus, FileSignature, Pencil, RotateCcw, Search, Star, UserCheck, UserX, XCircle } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { ManagerSelect } from '@/features/employees/components/manager-select';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { EmploymentType, Gender, MaritalStatus } from '@/features/employees/types';
import { RecruitmentMessages } from '@/features/recruitment/messages';
import { useRefreshRecruitment } from '../hooks/useRecruitment';
import { hireSchema, reasonSchema, type HireForm, type ReasonForm } from '../schemas/recruitment.schema';
import { recruitmentService as svc } from '../services/recruitment.service';
import type { CandidateDetail, CandidateMove, EmploymentTypeCode } from '../types';
import { CandidateModal } from './candidate-modal';
import { InterviewModal } from './interviews';
import { OfferModal } from './offers';

type Dialog = 'edit' | 'reject' | 'withdraw' | 'schedule' | 'offer' | 'hire';
const done: Record<CandidateMove, string> = {
  screen: RecruitmentMessages.Screened, shortlist: RecruitmentMessages.Shortlisted, reject: RecruitmentMessages.Rejected,
  withdraw: RecruitmentMessages.Withdrawn, reconsider: RecruitmentMessages.Reconsidered,
};

/** The buttons for what the signed-in user may do with the candidate now. */
export function CandidateActionButtons({ detail }: { detail: CandidateDetail }) {
  const refresh = useRefreshRecruitment();
  const [busy, setBusy] = useState<CandidateMove | null>(null);
  const [dialog, setDialog] = useState<Dialog | null>(null);
  const c = detail.candidate;
  const a = c.actions;
  const close = (v: boolean) => !v && setDialog(null);

  const quick = async (move: CandidateMove) => {
    setBusy(move);
    try {
      await svc.moveCandidate(c.id, move);
      toast.success(done[move]);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  return (
    <div className="flex flex-wrap gap-2">
      {a.hire && <Button onClick={() => setDialog('hire')}><UserCheck className="h-4 w-4" aria-hidden /> Hire</Button>}
      {a.offer && <Button onClick={() => setDialog('offer')}><FileSignature className="h-4 w-4" aria-hidden /> Make an offer</Button>}
      {a.schedule && <Button variant={a.offer ? 'secondary' : 'primary'} onClick={() => setDialog('schedule')}><CalendarPlus className="h-4 w-4" aria-hidden /> Schedule interview</Button>}
      {a.screen && <Button variant="secondary" loading={busy === 'screen'} onClick={() => quick('screen')}><Search className="h-4 w-4" aria-hidden /> Screen</Button>}
      {a.shortlist && <Button variant="secondary" loading={busy === 'shortlist'} onClick={() => quick('shortlist')}><Star className="h-4 w-4" aria-hidden /> Shortlist</Button>}
      {a.reconsider && <Button variant="secondary" loading={busy === 'reconsider'} onClick={() => quick('reconsider')}><RotateCcw className="h-4 w-4" aria-hidden /> Reconsider</Button>}
      {a.edit && <Button variant="secondary" onClick={() => setDialog('edit')}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>}
      {a.reject && <Button variant="ghost" onClick={() => setDialog('reject')}><XCircle className="h-4 w-4" aria-hidden /> Reject</Button>}
      {a.withdraw && <Button variant="ghost" onClick={() => setDialog('withdraw')}><UserX className="h-4 w-4" aria-hidden /> Candidate withdrew</Button>}

      <CandidateModal open={dialog === 'edit'} onOpenChange={close} jobId={c.jobPostingId} candidate={c} />
      <InterviewModal open={dialog === 'schedule'} onOpenChange={close} candidateId={c.id} />
      <OfferModal open={dialog === 'offer'} onOpenChange={close} candidateId={c.id} />
      <ReasonModal open={dialog === 'reject'} onOpenChange={close} candidateId={c.id} move="reject" hasLiveOffer={c.offerStatus === 2} />
      <ReasonModal open={dialog === 'withdraw'} onOpenChange={close} candidateId={c.id} move="withdraw" hasLiveOffer={c.offerStatus === 2} />
      <HireModal open={dialog === 'hire'} onOpenChange={close} detail={detail} />
    </div>
  );
}

function ReasonModal({ open, onOpenChange, candidateId, move, hasLiveOffer }: {
  open: boolean; onOpenChange: (v: boolean) => void; candidateId: number; move: 'reject' | 'withdraw'; hasLiveOffer: boolean;
}) {
  const refresh = useRefreshRecruitment();
  const rejecting = move === 'reject';
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<ReasonForm>({ resolver: zodResolver(reasonSchema(rejecting)) });

  useEffect(() => { if (open) { setFormError(null); reset({ reason: '' }); } }, [open, reset]);

  const onSubmit = async (v: ReasonForm) => {
    setFormError(null);
    try {
      await svc.moveCandidate(candidateId, move, v.reason);
      toast.success(done[move]);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['reason']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={rejecting ? 'Reject candidate' : 'Candidate withdrew'}
      description={hasLiveOffer ? 'Their offer is withdrawn and the link stops working.' : rejecting ? 'Only your team sees the reason.' : 'Use this when the candidate pulls out.'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="reason-form" variant={rejecting ? 'danger' : 'primary'} loading={isSubmitting}>{rejecting ? 'Reject' : 'Mark as withdrawn'}</Button>
      </>}>
      <form id="reason-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label={rejecting ? 'Reason' : 'Reason (optional)'} htmlFor="rs-reason" error={errors.reason?.message}>
          <Textarea id="rs-reason" rows={3} autoFocus aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
      </form>
    </Modal>
  );
}

const hireFields = ['branchId', 'managerId', 'employmentType', 'nationalId', 'dateOfBirth', 'gender', 'maritalStatus', 'address'] as const;

/** Create the employee record from the accepted offer (department and designation come from the posting and offer). */
function HireModal({ open, onOpenChange, detail }: { open: boolean; onOpenChange: (v: boolean) => void; detail: CandidateDetail }) {
  const refresh = useRefreshRecruitment();
  const router = useRouter();
  const branches = useLookup('branches');
  const c = detail.candidate;
  const accepted = detail.offers.find((o) => o.status === 3);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<HireForm>({ resolver: zodResolver(hireSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset({ branchId: 0, managerId: null, employmentType: 0, nationalId: '', dateOfBirth: '', gender: 0, maritalStatus: 0, address: '' });
  }, [open, reset]);

  const onSubmit = async (v: HireForm) => {
    setFormError(null);
    try {
      const d = await svc.hire(c.id, {
        ...v, employmentType: v.employmentType ? (v.employmentType as EmploymentTypeCode) : null, address: v.address || null,
      });
      toast.success(RecruitmentMessages.Hired(c.fullName));
      await refresh();
      onOpenChange(false);
      if (d.candidate.employeeId) router.push(`/app/employees/${d.candidate.employeeId}`);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, hireFields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} wide title={`Hire ${c.fullName}`}
      description={accepted
        ? `Creates their employee record as ${accepted.designationTitle ?? c.jobTitle}, joining ${formatDate(accepted.joiningDate)}. It uses one seat of your plan.`
        : 'Creates their employee record. It uses one seat of your plan.'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="hire-form" loading={isSubmitting}>Create employee</Button>
      </>}>
      <form id="hire-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Branch" htmlFor="hr-branch" error={errors.branchId?.message}>
            <Select id="hr-branch" autoFocus aria-invalid={!!errors.branchId} {...register('branchId', { valueAsNumber: true })}>
              <option value={0}>Choose…</option>
              {(branches.data ?? []).map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
            </Select>
          </Field>
          <Field label="Employment type" htmlFor="hr-type" error={errors.employmentType?.message}>
            <Select id="hr-type" {...register('employmentType', { valueAsNumber: true })}>
              <option value={0}>Same as the posting</option>
              {Object.entries(EmploymentType).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Reports to" htmlFor="hr-mgr" error={errors.managerId?.message}>
            <Controller control={control} name="managerId" render={({ field }) => (
              <ManagerSelect id="hr-mgr" value={field.value ?? null} onChange={field.onChange} />
            )} />
          </Field>
          <Field label="National ID" htmlFor="hr-nid" error={errors.nationalId?.message}>
            <Input id="hr-nid" autoComplete="off" aria-invalid={!!errors.nationalId} {...register('nationalId')} />
          </Field>
          <Field label="Date of birth" htmlFor="hr-dob" error={errors.dateOfBirth?.message}>
            <Input id="hr-dob" type="date" aria-invalid={!!errors.dateOfBirth} {...register('dateOfBirth')} />
          </Field>
          <Field label="Gender" htmlFor="hr-gender" error={errors.gender?.message}>
            <Select id="hr-gender" aria-invalid={!!errors.gender} {...register('gender', { valueAsNumber: true })}>
              <option value={0}>Choose…</option>
              {Object.entries(Gender).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Marital status" htmlFor="hr-marital" error={errors.maritalStatus?.message}>
            <Select id="hr-marital" aria-invalid={!!errors.maritalStatus} {...register('maritalStatus', { valueAsNumber: true })}>
              <option value={0}>Choose…</option>
              {Object.entries(MaritalStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
        </div>
        <Field label="Address" htmlFor="hr-addr" error={errors.address?.message} hint="Optional">
          <Textarea id="hr-addr" rows={2} {...register('address')} />
        </Field>
      </form>
    </Modal>
  );
}
