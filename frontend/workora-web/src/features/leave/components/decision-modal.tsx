'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { formatDays, formatLeaveRange } from '../format';
import { useRefreshLeave } from '../hooks/useLeave';
import { commentSchema, type CommentForm } from '../schemas/leave.schema';
import { leaveService as svc } from '../services/leave.service';
import type { LeaveRequest } from '../types';
import { ApprovalTrail, LeaveStatusBadge } from './leave-status';
import { LeaveMessages } from '@/features/leave/messages';

export type LeaveAction = 'approve' | 'reject' | 'cancel';

const copy: Record<LeaveAction, { title: string; button: string; done: string; field: string; note?: string }> = {
  approve: { title: 'Approve leave', button: 'Approve', done: LeaveMessages.LeaveApproved, field: 'Note (optional)' },
  reject: { title: 'Reject leave', button: 'Reject', done: LeaveMessages.LeaveRejected, field: 'Reason for rejecting', note: 'The days go back to the balance.' },
  cancel: { title: 'Cancel leave', button: 'Cancel leave', done: LeaveMessages.LeaveCancelled, field: '', note: 'The days go back to the balance.' },
};

/** Approve, reject or cancel one request. */
export function LeaveDecisionModal({ decision, onOpenChange }: { decision: { request: LeaveRequest; action: LeaveAction } | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshLeave();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<CommentForm>({ resolver: zodResolver(commentSchema) });
  useEffect(() => { if (decision) { setFormError(null); reset({ comments: '' }); } }, [decision, reset]);
  if (!decision) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const { request: r, action } = decision;
  const text = copy[action];

  const onSubmit = async (v: CommentForm) => {
    setFormError(null);
    // FR-APPR.2: a rejection always says why.
    if (action === 'reject' && !v.comments) { setError('comments', { message: LeaveMessages.GiveRejectionReason }); return; }
    try {
      const comments = v.comments || null;
      const updated = action === 'approve' ? await svc.approve(r.id, comments) : action === 'reject' ? await svc.reject(r.id, comments) : await svc.cancel(r.id);
      toast.success(action === 'approve' && updated.status === 2 ? LeaveMessages.ApprovedNowWaitingForHR : text.done);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={`${text.title}${r.employeeName ? ` for ${r.employeeName}` : ''}`}
      description={text.note}
      footer={
        <>
          <Button variant="secondary" onClick={() => onOpenChange(false)}>{action === 'cancel' ? 'Keep it' : 'Close'}</Button>
          <Button type="submit" form="leave-decision-form" loading={isSubmitting} variant={action === 'approve' ? 'primary' : 'danger'}>{text.button}</Button>
        </>
      }
    >
      <form id="leave-decision-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <dl className="grid grid-cols-2 gap-3 rounded-lg bg-slate-50 p-3 text-sm dark:bg-slate-800/50">
          <div><dt className="text-xs text-slate-500">Leave</dt><dd>{r.leaveTypeName ?? '—'} · {formatDays(r.daysCount)}</dd></div>
          <div><dt className="text-xs text-slate-500">Dates</dt><dd>{formatLeaveRange(r.startDate, r.endDate)}</dd></div>
          <div className="col-span-2"><dt className="text-xs text-slate-500">Reason</dt><dd className="whitespace-pre-line">{r.reason}</dd></div>
          <div><dt className="text-xs text-slate-500">Status</dt><dd><LeaveStatusBadge status={r.status} /></dd></div>
          <div><dt className="text-xs text-slate-500">Applied</dt><dd>{formatDate(r.createdAt, 'dd MMM yyyy')}</dd></div>
        </dl>
        <ApprovalTrail request={r} />
        {action !== 'cancel' && (
          <Field label={text.field} htmlFor="ld-comments" error={errors.comments?.message}>
            <Textarea id="ld-comments" rows={2} {...register('comments')} />
          </Field>
        )}
      </form>
    </Modal>
  );
}
