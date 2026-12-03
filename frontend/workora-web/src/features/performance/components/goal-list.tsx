'use client';

import { Ban, Pencil, TrendingUp } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshPerformance } from '../hooks/usePerformance';
import { performanceService as svc } from '../services/performance.service';
import type { Goal } from '../types';
import { GoalFormModal, GoalProgressModal } from './goal-modals';
import { GoalStatusBadge, ProgressBar } from './review-bits';
import { PerformanceMessages } from '@/features/performance/messages';

/** Goals as cards with progress and the actions the user may take. */
export function GoalList({ goals, showEmployee, empty }: { goals: Goal[]; showEmployee?: boolean; empty: string }) {
  const refresh = useRefreshPerformance();
  const [editing, setEditing] = useState<Goal | null>(null);
  const [progressing, setProgressing] = useState<Goal | null>(null);
  const [cancelling, setCancelling] = useState<Goal | null>(null);

  if (goals.length === 0) return <EmptyState title="No goals" description={empty} />;

  const cancel = async (g: Goal) => {
    try {
      await svc.cancelGoal(g.id);
      toast.success(PerformanceMessages.GoalCancelled);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  return (
    <>
      <ul className="divide-y divide-slate-100 dark:divide-slate-800">
        {goals.map((g) => (
          <li key={g.id} className={cn('flex flex-wrap items-start justify-between gap-3 p-4', g.status === 3 && 'opacity-60')}>
            <div className="min-w-0 flex-1">
              <p className="font-medium text-slate-900 dark:text-slate-100">{g.title}</p>
              <p className="text-xs text-slate-500">
                {showEmployee && <>{g.employeeName} · </>}
                By <span className={cn(g.isOverdue && 'font-medium text-red-600 dark:text-red-400')}>{formatDate(g.targetDate)}{g.isOverdue ? ' (late)' : ''}</span>
                {g.setByName && !g.isMine && <> · set by {g.setByName}</>}
              </p>
              {g.description && <p className="mt-1 whitespace-pre-line text-sm text-slate-600 dark:text-slate-300">{g.description}</p>}
              {g.progressNote && <p className="mt-1 text-sm text-slate-500">Latest: {g.progressNote}</p>}
            </div>
            <div className="flex flex-col items-end gap-2">
              <div className="flex items-center gap-3">
                <ProgressBar value={g.progress} tone={g.status === 2 ? 'success' : g.status === 3 ? 'muted' : 'brand'} />
                <GoalStatusBadge status={g.status} />
              </div>
              {(g.actions.progress || g.actions.edit || g.actions.cancel) && (
                <div className="flex gap-1">
                  {g.actions.progress && <Button size="sm" variant="secondary" onClick={() => setProgressing(g)}><TrendingUp className="h-4 w-4" aria-hidden /> Progress</Button>}
                  {g.actions.edit && <Button size="sm" variant="ghost" aria-label={`Edit ${g.title}`} onClick={() => setEditing(g)}><Pencil className="h-4 w-4" aria-hidden /></Button>}
                  {g.actions.cancel && <Button size="sm" variant="ghost" aria-label={`Cancel ${g.title}`} onClick={() => setCancelling(g)}><Ban className="h-4 w-4" aria-hidden /></Button>}
                </div>
              )}
            </div>
          </li>
        ))}
      </ul>
      <GoalFormModal open={!!editing} onOpenChange={(v) => !v && setEditing(null)} editing={editing ?? undefined} />
      {progressing && <GoalProgressModal goal={progressing} open onOpenChange={(v) => !v && setProgressing(null)} />}
      <ConfirmModal open={!!cancelling} onOpenChange={(v) => !v && setCancelling(null)} title="Cancel this goal?" danger confirmLabel="Cancel goal"
        description="It stays in the list as cancelled and can no longer be updated."
        onConfirm={() => cancel(cancelling!)} />
    </>
  );
}
