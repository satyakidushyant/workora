'use client';

import { ArrowLeft, FastForward, Trash2, Undo2, UserCog } from 'lucide-react';
import Link from 'next/link';
import { useRouter, useSearchParams } from 'next/navigation';
import { use, useState, type ReactNode } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeeChoiceModal } from '@/features/performance/components/employee-choice-modal';
import { RatingFormCard } from '@/features/performance/components/rating-form';
import { RatingDisplay, ReviewStatusBadge } from '@/features/performance/components/review-bits';
import { useRefreshPerformance, useReview } from '@/features/performance/hooks/usePerformance';
import { performanceService as svc } from '@/features/performance/services/performance.service';
import { PerformanceMessages } from '@/features/performance/messages';

type Dialog = 'skip' | 'return' | 'reviewer' | 'remove' | null;

function Written({ rating, comments, by }: { rating: number | null; comments: string | null; by?: string }) {
  return (
    <div className="space-y-2">
      <RatingDisplay rating={rating} />
      {comments && <p className="whitespace-pre-line text-sm text-slate-800 dark:text-slate-200">{comments}</p>}
      {by && <p className="text-xs text-slate-500">{by}</p>}
    </div>
  );
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return <Card><CardHeader title={title} /><CardBody>{children}</CardBody></Card>;
}

function ReviewPage({ id }: { id: string }) {
  const router = useRouter();
  const { data: r, error, isLoading, mutate } = useReview(id);
  const refresh = useRefreshPerformance();
  const fromMine = useSearchParams().get('from') === 'my';
  const canTeam = useHasPermission(Permissions.PerformanceView);
  const isHr = useHasPermission(Permissions.PerformanceManage);
  const [dialog, setDialog] = useState<Dialog>(null);
  const close = (v: boolean) => !v && setDialog(null);

  const toTeam = canTeam && !fromMine;
  const back = (
    <Link href={toTeam ? '/app/performance' : '/app/my/performance'} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
      <ArrowLeft className="h-4 w-4" /> {toTeam ? 'Performance' : 'My performance'}
    </Link>
  );
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !r) return <>{back}<Skeleton className="h-40" /></>;

  const a = r.actions;
  const run = async (fn: () => Promise<unknown>, done: string) => {
    try {
      await fn();
      toast.success(done);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };
  const when = (iso: string | null) => (iso ? formatDate(iso) : '');
  const reviewer = r.reviewerName ?? 'HR';

  return (
    <>
      {back}
      <PageHeader
        title={r.isMine ? `My review · ${r.cycleName}` : `${r.employeeName} · ${r.cycleName}`}
        description={<span className="flex flex-wrap items-center gap-2"><ReviewStatusBadge status={r.status} />
          {formatDate(r.periodStart)} – {formatDate(r.periodEnd)} · due {formatDate(r.dueDate)}</span>}
        actions={(a.skipSelfReview || a.returnToManager || a.changeReviewer || a.remove) && (
          <div className="flex flex-wrap gap-2">
            {a.skipSelfReview && <Button variant="secondary" onClick={() => setDialog('skip')}><FastForward className="h-4 w-4" aria-hidden /> Skip self review</Button>}
            {a.returnToManager && <Button variant="secondary" onClick={() => setDialog('return')}><Undo2 className="h-4 w-4" aria-hidden /> Return to manager</Button>}
            {a.changeReviewer && <Button variant="secondary" onClick={() => setDialog('reviewer')}><UserCog className="h-4 w-4" aria-hidden /> Change reviewer</Button>}
            {a.remove && <Button variant="secondary" onClick={() => setDialog('remove')}><Trash2 className="h-4 w-4" aria-hidden /> Remove from cycle</Button>}
          </div>
        )}
      />

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          <Section title="Self review">
            {a.selfReview ? (
              <RatingFormCard reviewId={r.id} step="self-review" label="How did the period go for you?" submitLabel="Hand in self review"
                hint={`Your manager (${reviewer}) reads this next. You cannot change it after handing it in.`} />
            ) : r.selfReviewSkipped ? <p className="text-sm text-slate-500">Skipped by HR.</p>
              : r.selfRating ? <Written rating={r.selfRating} comments={r.selfComments} by={`Handed in ${when(r.selfReviewedAt)}`} />
              : <p className="text-sm text-slate-500">{r.isMine ? 'Not open.' : `Waiting for ${r.employeeName}.`}</p>}
          </Section>

          <Section title="Manager review">
            {a.managerReview ? (
              <RatingFormCard reviewId={r.id} step="manager-review" label={`Your rating for ${r.employeeName}`} submitLabel={isHr ? 'Hand in review' : 'Send to HR'}
                hint="HR signs off the final rating. The employee sees your review once it is final." />
            ) : r.managerRating ? <Written rating={r.managerRating} comments={r.managerComments} by={`${r.managerReviewedByName ?? ''} · ${when(r.managerReviewedAt)}`} />
              : <p className="text-sm text-slate-500">
                {r.isMine && r.status !== 4 && r.status > 2 ? `${reviewer} reviews next; you will see it once it is final.`
                  : r.status === 2 ? 'After the self review.' : r.status === 3 ? `Waiting for ${reviewer}.` : 'Not shared yet.'}
              </p>}
          </Section>

          <Section title="Final rating">
            {a.finalize ? (
              <RatingFormCard reviewId={r.id} step="finalize" label="Final rating" submitLabel="Make final" initialRating={r.managerRating}
                hint="Starts at the manager's rating. Once final, the employee sees everything." />
            ) : r.finalRating ? <Written rating={r.finalRating} comments={r.finalComments} by={`${r.finalizedByName ?? ''} · ${when(r.finalizedAt)}`} />
              : <p className="text-sm text-slate-500">HR signs off after the manager review.</p>}
          </Section>
        </div>
        <Card className="self-start">
          <CardHeader title="Details" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Employee', value: <span>{r.employeeName}<span className="block text-xs text-slate-500">{r.employeeCode}</span></span> },
              { label: 'Reviewer', value: reviewer },
              { label: 'Cycle', value: r.cycleName },
              { label: 'Due', value: formatDate(r.dueDate) },
            ]} />
          </CardBody>
        </Card>
      </div>

      <ConfirmModal open={dialog === 'skip'} onOpenChange={close} title="Skip the self review?" confirmLabel="Skip"
        description={`${reviewer} can then write the manager review without ${r.employeeName}'s self review.`}
        onConfirm={() => run(() => svc.move(r.id, 'skip-self-review'), PerformanceMessages.SelfReviewSkipped)} />
      <ConfirmModal open={dialog === 'return'} onOpenChange={close} title="Return to the manager?" confirmLabel="Return"
        description={`${reviewer} writes the manager review again.`}
        onConfirm={() => run(() => svc.move(r.id, 'return-to-manager'), PerformanceMessages.ReturnedToManager)} />
      <EmployeeChoiceModal open={dialog === 'reviewer'} onOpenChange={close} title="Change reviewer" label="Reviewer" confirmLabel="Save"
        allowNone="Leave empty for HR to write the manager review." initial={r.reviewerEmployeeId}
        onConfirm={(emp) => run(() => svc.changeReviewer(r.id, emp), PerformanceMessages.ReviewerChanged)} />
      <ConfirmModal open={dialog === 'remove'} onOpenChange={close} title={`Remove ${r.employeeName} from ${r.cycleName}?`} danger confirmLabel="Remove"
        description="Their review in this cycle is deleted, with anything already written."
        onConfirm={() => run(() => svc.remove(r.id), PerformanceMessages.RemovedFromCycle).then(() => router.push(`/app/performance/cycles/${r.cycleId}`))} />
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const canTeam = useHasPermission(Permissions.PerformanceView);
  if (!isUuid(id)) return <LinkOutOfDate listHref={canTeam ? '/app/performance' : '/app/my/performance'} listLabel={canTeam ? 'Performance' : 'My performance'} />;
  return <RequirePermission permission={Permissions.PerformanceSelf}><ReviewPage id={id} /></RequirePermission>;
}
