import { Skeleton } from '@workora/shared/components/ui/feedback';
import { formatDays } from '../format';
import type { LeaveBalance } from '../types';

/** One card per leave type: what is left, and how it adds up. */
export function BalanceCards({ balances, loading }: { balances: LeaveBalance[] | undefined; loading?: boolean }) {
  if (loading && !balances) {
    return <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-28 rounded-3xl" />)}</div>;
  }
  if (!balances?.length) {
    return <p className="text-sm text-slate-500">No leave types are set up for this company yet.</p>;
  }
  return (
    <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
      {balances.map((b) => (
        <li key={b.leaveTypeId} className="glass rounded-3xl p-5">
          <p className="flex items-center justify-between text-sm text-slate-500">
            <span className="truncate">{b.leaveTypeName}</span>
            <code className="text-xs">{b.leaveTypeCode}</code>
          </p>
          <p className={`mt-2 text-4xl font-extralight tracking-tight tabular-nums ${b.availableDays < 0 ? 'text-red-600' : 'text-slate-900 dark:text-slate-100'}`}>
            {formatDays(b.availableDays)}
          </p>
          <p className="mt-1 text-xs text-slate-500">
            {formatDays(b.allocatedDays)} given · {formatDays(b.usedDays)} taken{b.pendingDays ? ` · ${formatDays(b.pendingDays)} waiting` : ''}{b.carriedForwardDays ? ` · ${formatDays(b.carriedForwardDays)} carried from last year` : ''}{b.encashedDays ? ` · ${formatDays(b.encashedDays)} of the taken encashed` : ''}
          </p>
        </li>
      ))}
    </ul>
  );
}
