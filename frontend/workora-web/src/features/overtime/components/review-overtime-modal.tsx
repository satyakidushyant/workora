'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshOvertime } from '../hooks/useOvertime';
import { overtimeService as svc } from '../services/overtime.service';
import type { OvertimeRequest } from '../types';
import { OvertimeDetails } from './overtime-details';
import { OvertimeStatusBadge } from './overtime-status';
import { OvertimeMessages } from '@/features/overtime/messages';

/** An overtime request; reviewers can approve it (optional comment) or reject it (reason needed). */
export function ReviewOvertimeModal({ request: o, onOpenChange }: { request: OvertimeRequest | null; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshOvertime();
  const [comments, setComments] = useState('');
  const [busy, setBusy] = useState<'approve' | 'reject' | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [reasonError, setReasonError] = useState<string | null>(null);

  useEffect(() => {
    if (o) { setComments(''); setFormError(null); setReasonError(null); }
  }, [o]);

  if (!o) return null;

  const act = async (what: 'approve' | 'reject') => {
    setFormError(null);
    setReasonError(null);
    if (what === 'reject' && !comments.trim()) { setReasonError('Give a reason'); return; }
    if (comments.length > 500) { setReasonError('At most 500 characters'); return; }
    setBusy(what);
    try {
      if (what === 'approve') await svc.approve(o.id, comments.trim() || undefined);
      else await svc.reject(o.id, comments.trim());
      toast.success(what === 'approve' ? OvertimeMessages.OvertimeApproved : OvertimeMessages.OvertimeRejected);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  return (
    <Modal open onOpenChange={onOpenChange} title={`${o.employeeName} · Overtime`}
      description={<span className="flex items-center gap-2">{o.employeeCode} <OvertimeStatusBadge status={o.status} /></span>}
      footer={o.canReview ? <>
        <Button variant="secondary" onClick={() => act('reject')} loading={busy === 'reject'} disabled={!!busy}>Reject</Button>
        <Button onClick={() => act('approve')} loading={busy === 'approve'} disabled={!!busy}>Approve</Button>
      </> : <Button variant="secondary" onClick={() => onOpenChange(false)}>Close</Button>}>
      <div className="space-y-4">
        {formError && <Alert tone="danger" title={formError} />}
        <OvertimeDetails request={o} />
        {o.canReview && (
          <Field label="Comment" htmlFor="ro-comments" error={reasonError ?? undefined} hint="Optional when approving; needed when rejecting.">
            <Textarea id="ro-comments" rows={2} value={comments} aria-invalid={!!reasonError} onChange={(e) => setComments(e.target.value)} />
          </Field>
        )}
      </div>
    </Modal>
  );
}
