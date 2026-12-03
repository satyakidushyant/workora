import { Badge } from '@workora/shared/components/ui/badge';
import { cn } from '@workora/shared/lib/utils';
import { ratingLabels, reviewTone } from '../format';
import { GoalStatus, ReviewStatus, type GoalStatusCode, type ReviewStatusCode } from '../types';

export function ReviewStatusBadge({ status }: { status: ReviewStatusCode }) {
  return <Badge tone={reviewTone(status)}>{ReviewStatus[status]}</Badge>;
}

export function GoalStatusBadge({ status }: { status: GoalStatusCode }) {
  return <Badge tone={status === 2 ? 'success' : status === 3 ? 'neutral' : 'info'}>{GoalStatus[status]}</Badge>;
}

/** Five dots with the rating's meaning. */
export function RatingDisplay({ rating, className }: { rating: number | null | undefined; className?: string }) {
  if (!rating) return <span className="text-slate-400">—</span>;
  return (
    <span className={cn('inline-flex items-center gap-2', className)} aria-label={`${rating} of 5, ${ratingLabels[rating]}`}>
      <span className="flex gap-0.5" aria-hidden>
        {[1, 2, 3, 4, 5].map((n) => (
          <span key={n} className={cn('h-2.5 w-2.5 rounded-full', n <= rating ? 'bg-brand-500' : 'bg-slate-200 dark:bg-slate-700')} />
        ))}
      </span>
      <span className="text-sm text-slate-700 dark:text-slate-300">{rating} · {ratingLabels[rating]}</span>
    </span>
  );
}

/** Pick a rating from 1 to 5. */
export function RatingInput({ id, value, onChange, invalid }: { id: string; value: number | undefined; onChange: (v: number) => void; invalid?: boolean }) {
  return (
    <div id={id} role="radiogroup" aria-invalid={invalid} className="grid gap-2 sm:grid-cols-5">
      {[1, 2, 3, 4, 5].map((n) => (
        <button key={n} type="button" role="radio" aria-checked={value === n} onClick={() => onChange(n)}
          className={cn('rounded-lg border px-2 py-2 text-left text-sm transition-colors',
            value === n ? 'border-brand-500 bg-brand-50 ring-1 ring-brand-500 dark:bg-brand-950'
              : invalid ? 'border-red-300 dark:border-red-800' : 'border-slate-200 hover:border-slate-300 dark:border-slate-700')}>
          <span className="block text-lg font-semibold tabular-nums text-slate-900 dark:text-slate-100">{n}</span>
          <span className="block text-xs text-slate-500">{ratingLabels[n]}</span>
        </button>
      ))}
    </div>
  );
}

/** A progress bar with its percentage. */
export function ProgressBar({ value, tone = 'brand' }: { value: number; tone?: 'brand' | 'success' | 'muted' }) {
  return (
    <span className="flex items-center gap-2">
      <span className="h-2 w-24 overflow-hidden rounded-full bg-slate-200 dark:bg-slate-700" role="progressbar" aria-valuenow={value} aria-valuemin={0} aria-valuemax={100}>
        <span className={cn('block h-full rounded-full', tone === 'success' ? 'bg-emerald-500' : tone === 'muted' ? 'bg-slate-400' : 'bg-brand-500')} style={{ width: `${value}%` }} />
      </span>
      <span className="text-sm tabular-nums text-slate-600 dark:text-slate-300">{value}%</span>
    </span>
  );
}
