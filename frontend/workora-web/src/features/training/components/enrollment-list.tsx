'use client';

import { ClipboardCheck, LogOut, Star } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { TrainingMessages } from '@/features/training/messages';
import { useRefreshTraining } from '../hooks/useTraining';
import { trainingService as svc } from '../services/training.service';
import type { TrainingEnrollment, TrainingProgramDetail } from '../types';
import { EnrollmentStatusBadge, Stars } from './badges';
import { FeedbackModal, OutcomeModal } from './enrollment-modals';

type Asking = { enrollment: TrainingEnrollment; what: 'withdraw' | 'outcome' | 'feedback' } | null;

/** Who is in a program (as far as the caller may see), with what the caller may do on each seat. */
export function EnrollmentList({ detail, linkProfiles }: { detail: TrainingProgramDetail; linkProfiles: boolean }) {
  const refresh = useRefreshTraining();
  const [asking, setAsking] = useState<Asking>(null);
  const close = (v: boolean) => !v && setAsking(null);
  const rows = detail.enrollments;

  const withdraw = async () => {
    try {
      await svc.withdraw(asking!.enrollment.id);
      toast.success(TrainingMessages.Withdrawn);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  if (rows.length === 0) {
    return <EmptyState title="Nobody enrolled yet" description={detail.actions.nominate ? 'Nominate people, or let them sign up once it is announced.' : undefined} />;
  }

  return (
    <>
      <ul className="divide-y divide-slate-200 dark:divide-slate-800">
        {rows.map((e) => (
          <li key={e.id} className="flex flex-col gap-3 py-3 sm:flex-row sm:items-start sm:justify-between">
            <div className="min-w-0">
              <p className="text-sm font-medium text-slate-900 dark:text-slate-100">
                {linkProfiles && !e.isMine
                  ? <Link href={`/app/employees/${e.employeeId}`} className="hover:underline">{e.employeeName}</Link>
                  : e.employeeName}
                {e.isMine && <span className="ml-1.5 text-xs font-normal text-slate-500">(you)</span>}
                <span className="ml-2 text-xs font-normal text-slate-500">{e.employeeCode}{e.departmentName ? ` · ${e.departmentName}` : ''}</span>
              </p>
              <p className="mt-0.5 text-xs text-slate-500">
                {e.nominatedByName ? `Nominated by ${e.nominatedByName}` : 'Signed up'} on {formatDate(e.enrolledAt)}
                {e.score != null && <> · Score {e.score}/100</>}
              </p>
              {e.rating != null && (
                <p className="mt-1 flex flex-wrap items-center gap-2 text-xs text-slate-500">
                  <Stars rating={e.rating} />{e.feedback && <span className="text-slate-600 dark:text-slate-300">“{e.feedback}”</span>}
                </p>
              )}
            </div>
            <div className="flex shrink-0 flex-wrap items-center gap-2">
              <EnrollmentStatusBadge status={e.status} />
              {e.actions.giveFeedback && (
                <Button size="sm" onClick={() => setAsking({ enrollment: e, what: 'feedback' })}><Star className="h-4 w-4" aria-hidden /> Rate it</Button>
              )}
              {e.actions.recordOutcome && (
                <Button size="sm" variant="secondary" onClick={() => setAsking({ enrollment: e, what: 'outcome' })}>
                  <ClipboardCheck className="h-4 w-4" aria-hidden /> Outcome
                </Button>
              )}
              {e.actions.withdraw && (
                <Button size="sm" variant="ghost" onClick={() => setAsking({ enrollment: e, what: 'withdraw' })}>
                  <LogOut className="h-4 w-4" aria-hidden /> Withdraw
                </Button>
              )}
            </div>
          </li>
        ))}
      </ul>

      <OutcomeModal enrollment={asking?.what === 'outcome' ? asking.enrollment : null} open={asking?.what === 'outcome'} onOpenChange={close} />
      <FeedbackModal enrollment={asking?.what === 'feedback' ? asking.enrollment : null} programTitle={detail.program.title}
        open={asking?.what === 'feedback'} onOpenChange={close} />
      <ConfirmModal open={asking?.what === 'withdraw'} onOpenChange={close}
        title={asking?.enrollment.isMine ? 'Give up your seat?' : `Withdraw ${asking?.enrollment.employeeName ?? ''}?`}
        description="The seat goes back to the program. They can be nominated again later."
        confirmLabel="Withdraw" danger onConfirm={withdraw} />
    </>
  );
}
