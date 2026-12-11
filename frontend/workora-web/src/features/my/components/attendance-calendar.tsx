'use client';

import { Card } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { cn } from '@workora/shared/lib/utils';
import { STATUS_LABEL, STATUS_STYLE, calendarWeeks, dayDetail, type CalendarDay, type MyAttendanceCalendar } from '@/features/my/calendar';

const WEEK = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];

function DayCell({ d, onPick }: { d: CalendarDay; onPick?: (d: CalendarDay) => void }) {
  const style = STATUS_STYLE[d.status];
  const detail = dayDetail(d);
  const label = STATUS_LABEL[d.status];
  const n = Number(d.date.slice(8));
  const body = (
    <>
      <span className={cn('flex h-7 w-7 items-center justify-center rounded-full text-sm tabular-nums',
        d.isToday ? 'bg-brand-600 font-semibold text-white on-brand' : d.isFuture ? 'text-slate-400' : 'font-medium text-slate-900 dark:text-slate-100')}>{n}</span>
      {label && (
        <span className={cn('mt-1.5 flex items-center gap-1.5 text-xs font-medium', style.text)}>
          <span className={cn('h-1.5 w-1.5 shrink-0 rounded-full', style.dot)} aria-hidden />
          <span className="truncate">{label}</span>
          {d.isLate && <span className="rounded-full bg-amber-500/15 px-1.5 text-[10px] text-amber-700 dark:text-amber-300">Late</span>}
        </span>
      )}
      {detail && <span className="mt-0.5 block truncate text-[11px] tabular-nums text-slate-500 dark:text-slate-400" title={detail}>{detail}</span>}
    </>
  );
  const cls = cn('flex h-full min-h-24 w-full flex-col items-start p-2 text-left sm:p-2.5', style.cell);
  return onPick && d.status !== 'none'
    ? <button type="button" className={cn(cls, 'transition-colors hover:bg-white/70 focus:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-brand-400/60 dark:hover:bg-white/10')} onClick={() => onPick(d)} aria-label={`${d.date}: ${label}${detail ? `, ${detail}` : ''}`}>{body}</button>
    : <div className={cls}>{body}</div>;
}

/** A month grid, Monday first; each day shows its status, times, holiday or leave. */
export function AttendanceCalendar({ data, loading, error, onRetry, onPick }: {
  data?: MyAttendanceCalendar; loading?: boolean; error?: string; onRetry?: () => void; onPick?: (d: CalendarDay) => void;
}) {
  if (error) return <Card><ErrorState message={error} onRetry={onRetry} /></Card>;
  const weeks = data ? calendarWeeks(data.year, data.month, data.days) : null;
  return (
    <Card className="overflow-hidden p-0">
      <div className="grid grid-cols-7 border-b border-slate-900/5 text-center text-xs font-medium text-slate-500 dark:border-white/10">
        {WEEK.map((w) => <div key={w} className="py-3">{w}</div>)}
      </div>
      {!weeks || loading
        ? <div className="grid grid-cols-7 gap-px p-px">{Array.from({ length: 35 }, (_, i) => <Skeleton key={i} className="h-24 rounded-none" />)}</div>
        : (
          <div role="grid" aria-label="Attendance calendar" className="divide-y divide-slate-900/5 dark:divide-white/10">
            {weeks.map((w, i) => (
              <div key={i} role="row" className="grid grid-cols-7 divide-x divide-slate-900/5 dark:divide-white/10">
                {w.map((d, j) => <div key={d?.date ?? `pad-${i}-${j}`} role="gridcell">{d ? <DayCell d={d} onPick={onPick} /> : <div className="h-full min-h-24 bg-slate-900/[0.02] dark:bg-white/[0.02]" />}</div>)}
              </div>
            ))}
          </div>
        )}
    </Card>
  );
}
