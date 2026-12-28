'use client';

import { ArrowLeft, Lock, Pencil, UserPlus, Users } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { use, useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { CycleFormModal } from '@/features/performance/components/cycle-form-modal';
import { EmployeeChoiceModal } from '@/features/performance/components/employee-choice-modal';
import { RatingDisplay, ReviewStatusBadge } from '@/features/performance/components/review-bits';
import { useCycle, useRefreshPerformance } from '@/features/performance/hooks/usePerformance';
import { performanceService as svc } from '@/features/performance/services/performance.service';
import type { Review } from '@/features/performance/types';
import { PerformanceMessages } from '@/features/performance/messages';

type Dialog = 'edit' | 'everyone' | 'one' | 'close' | null;

function CycleDetail({ id }: { id: string }) {
  const router = useRouter();
  const { data, error, isLoading, mutate } = useCycle(id);
  const refresh = useRefreshPerformance();
  const [dialog, setDialog] = useState<Dialog>(null);
  const close = (v: boolean) => !v && setDialog(null);

  const back = <Link href="/app/performance/cycles" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Review cycles</Link>;
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{back}<Skeleton className="h-40" /></>;

  const c = data.cycle;
  const open = c.status === 1;
  const add = async (v: { everyone: boolean; employeeIds?: string[] }) => {
    try {
      const { message } = await svc.addParticipants(c.id, v);
      toast.success(message ?? PerformanceMessages.Added);
      await refresh();
    } catch (e) {
      if (dialog === 'everyone') toast.error(ApiError.from(e).message);
      throw e;
    }
  };
  const closeCycle = async () => {
    try {
      await svc.closeCycle(c.id);
      toast.success(PerformanceMessages.CycleClosed);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  const tiles = [
    { label: 'Self review', value: c.counts.selfReview },
    { label: 'Manager review', value: c.counts.managerReview },
    { label: 'HR sign-off', value: c.counts.readyToFinalize },
    { label: 'Final', value: c.counts.finalized },
  ];
  const columns: Column<Review>[] = [
    { key: 'emp', header: 'Employee', cell: (r) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{r.employeeName}</span><span className="block text-xs text-slate-500">{r.employeeCode}</span></span>
    ) },
    { key: 'rev', header: 'Reviewer', cell: (r) => r.reviewerName ?? <span className="text-slate-500">HR</span> },
    { key: 'self', header: 'Self', cell: (r) => r.selfReviewSkipped ? <span className="text-slate-500">Skipped</span> : <RatingDisplay rating={r.selfRating} /> },
    { key: 'status', header: 'Status', cell: (r) => <ReviewStatusBadge status={r.status} /> },
    { key: 'final', header: 'Final', cell: (r) => <RatingDisplay rating={r.finalRating} /> },
  ];

  return (
    <>
      {back}
      <PageHeader title={c.name}
        description={<span className="flex flex-wrap items-center gap-2"><Badge tone={open ? 'info' : 'neutral'}>{open ? 'Open' : `Closed ${formatDate(c.closedAt)}`}</Badge>
          {formatDate(c.periodStart)} – {formatDate(c.periodEnd)} · reviews due {formatDate(c.dueDate)}</span>}
        actions={open && (
          <div className="flex flex-wrap gap-2">
            <Button onClick={() => setDialog('everyone')}><Users className="h-4 w-4" aria-hidden /> Add everyone</Button>
            <Button variant="secondary" onClick={() => setDialog('one')}><UserPlus className="h-4 w-4" aria-hidden /> Add employee</Button>
            <Button variant="secondary" onClick={() => setDialog('edit')}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>
            <Button variant="secondary" onClick={() => setDialog('close')}><Lock className="h-4 w-4" aria-hidden /> Close cycle</Button>
          </div>
        )} />
      <div className="mb-6 grid grid-cols-2 gap-3 sm:grid-cols-4">
        {tiles.map((t) => (
          <div key={t.label} className="rounded-lg border border-slate-200 bg-white p-4 dark:border-slate-800 dark:bg-slate-900">
            <span className="block text-sm text-slate-500">{t.label}</span>
            <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{t.value}</span>
          </div>
        ))}
      </div>
      <Card>
        <DataTable columns={columns} rows={data.appraisals} rowKey={(r) => String(r.id)}
          onRowClick={(r) => router.push(`/app/performance/reviews/${r.id}`)}
          empty={<EmptyState title="Nobody in this cycle yet" description={open ? 'Add everyone, or add people one by one.' : undefined} />} />
      </Card>

      <CycleFormModal open={dialog === 'edit'} onOpenChange={close} editing={c} />
      <ConfirmModal open={dialog === 'everyone'} onOpenChange={close} title="Add everyone?" confirmLabel="Add everyone"
        description="Every current employee who had joined by the end of the period gets a review. Their manager writes the manager review; people without a manager are reviewed by HR."
        onConfirm={() => add({ everyone: true })} />
      <EmployeeChoiceModal open={dialog === 'one'} onOpenChange={close} title="Add an employee" label="Employee" confirmLabel="Add"
        onConfirm={(emp) => add({ everyone: false, employeeIds: [emp!] })} />
      <ConfirmModal open={dialog === 'close'} onOpenChange={close} title={`Close ${c.name}?`} confirmLabel="Close cycle"
        description="Every review must be final. After closing, nothing in this cycle can change."
        onConfirm={closeCycle} />
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  if (!isUuid(id)) return <LinkOutOfDate listHref="/app/performance/cycles" listLabel="Review cycles" />;
  return <RequirePermission permission={Permissions.PerformanceManage}><CycleDetail id={id} /></RequirePermission>;
}
