import { Badge } from '@workora/shared/components/ui/badge';
import { cn } from '@workora/shared/lib/utils';
import { itemTone, percent, statusTone } from '../format';
import { OnboardingItemStatus, OnboardingStatus, type OnboardingItem, type OnboardingStatusCode } from '../types';

export function OnboardingStatusBadge({ status }: { status: OnboardingStatusCode }) {
  return <Badge tone={statusTone(status)}>{OnboardingStatus[status]}</Badge>;
}

export function ItemStatusBadge({ item }: { item: Pick<OnboardingItem, 'status' | 'isOverdue'> }) {
  const late = item.isOverdue && (item.status === 1 || item.status === 2);
  return <Badge tone={itemTone(item)}>{late ? 'Late' : OnboardingItemStatus[item.status]}</Badge>;
}

/** "3 of 12 done" with a thin bar. */
export function OnboardingProgress({ done, total, className }: { done: number; total: number; className?: string }) {
  const p = percent(done, total);
  return (
    <div className={cn('min-w-32', className)}>
      <div className="mb-1 flex justify-between text-xs text-slate-500"><span>{done} of {total} done</span><span className="tabular-nums">{p}%</span></div>
      <div className="h-1.5 rounded-full bg-slate-200 dark:bg-slate-800" role="progressbar" aria-valuenow={p} aria-valuemin={0} aria-valuemax={100} aria-label="Onboarding progress">
        <div className={cn('h-1.5 rounded-full', p === 100 ? 'bg-emerald-500' : 'bg-brand-600')} style={{ width: `${p}%` }} />
      </div>
    </div>
  );
}
