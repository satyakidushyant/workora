'use client';

import { format, getISODay, parseISO } from 'date-fns';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Input } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { cn } from '@workora/shared/lib/utils';
import { useState } from 'react';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { LeaveTabs } from '@/features/leave/components/leave-tabs';
import { formatLeaveRange } from '@/features/leave/format';
import { useLeaveCalendar } from '@/features/leave/hooks/useLeave';
import { isPending, type LeaveCalendarItem } from '@/features/leave/types';
import { currentMonth, daysBetween, localToday, monthRange } from '@/lib/dates';

const WEEKDAYS = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
const SHOWN = 3;

function onDay(items: LeaveCalendarItem[], day: string) {
  return items.filter((i) => i.startDate <= day && i.endDate >= day);
}

function LeaveCalendarPage() {
  const [month, setMonth] = useState(currentMonth());
  const [withPending, setWithPending] = useState(true);
  const range = monthRange(month);
  const { data, error, isLoading, mutate } = useLeaveCalendar(range.start, range.end, withPending);
  const days = daysBetween(range.start, range.end);
  const blanks = getISODay(parseISO(range.start)) - 1;
  const today = localToday();
  const items = data ?? [];

  return (
    <>
      <PageHeader title="Leave" description="Who is away, day by day." />
      <LeaveTabs />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-center gap-4 border-b border-slate-200 p-4 dark:border-slate-800">
          <Input aria-label="Month" type="month" className="w-44" value={month} onChange={(e) => e.target.value && setMonth(e.target.value)} />
          <Checkbox id="cal-pending" label="Show requests waiting for approval" checked={withPending} onChange={(e) => setWithPending(e.currentTarget.checked)} />
          <p className="ml-auto flex items-center gap-3 text-xs text-slate-500">
            <span className="flex items-center gap-1"><span className="h-2 w-2 rounded-full bg-emerald-500" /> Approved</span>
            {withPending && <span className="flex items-center gap-1"><span className="h-2 w-2 rounded-full bg-amber-500" /> Waiting</span>}
          </p>
        </div>
        {error ? (
          <ErrorState message={error.message} onRetry={() => mutate()} />
        ) : isLoading && !data ? (
          <Skeleton className="m-4 h-96" />
        ) : (
          <div className="overflow-x-auto">
            <div className="grid min-w-[44rem] grid-cols-7 text-sm" role="grid" aria-label={`Leave in ${format(parseISO(range.start), 'MMMM yyyy')}`}>
              {WEEKDAYS.map((d) => <div key={d} role="columnheader" className="border-b border-slate-200 px-2 py-2 text-xs font-medium text-slate-500 dark:border-slate-800">{d}</div>)}
              {Array.from({ length: blanks }, (_, i) => <div key={`b${i}`} className="border-b border-r border-slate-100 bg-slate-50/50 dark:border-slate-800 dark:bg-slate-900/40" />)}
              {days.map((day) => {
                const away = onDay(items, day);
                return (
                  <div key={day} role="gridcell" className="min-h-24 border-b border-r border-slate-100 p-1.5 dark:border-slate-800">
                    <p className={cn('mb-1 text-xs tabular-nums', day === today ? 'font-semibold text-brand-700 dark:text-brand-300' : 'text-slate-500')}>{Number(day.slice(8))}</p>
                    <ul className="space-y-0.5">
                      {away.slice(0, SHOWN).map((i) => (
                        <li
                          key={i.leaveRequestId}
                          title={`${i.employeeName} · ${i.leaveTypeName} · ${formatLeaveRange(i.startDate, i.endDate)}${isPending(i.status) ? ' (waiting)' : ''}`}
                          className={cn('truncate rounded px-1 py-0.5 text-xs', isPending(i.status)
                            ? 'bg-amber-50 text-amber-800 dark:bg-amber-500/10 dark:text-amber-300'
                            : 'bg-emerald-50 text-emerald-800 dark:bg-emerald-500/10 dark:text-emerald-300')}
                        >
                          {i.employeeName}
                        </li>
                      ))}
                      {away.length > SHOWN && (
                        <li className="px-1 text-xs text-slate-500" title={away.slice(SHOWN).map((i) => i.employeeName).join(', ')}>+{away.length - SHOWN} more</li>
                      )}
                    </ul>
                  </div>
                );
              })}
            </div>
          </div>
        )}
        {data && data.length === 0 && <p className="border-t border-slate-200 p-4 text-sm text-slate-500 dark:border-slate-800">Nobody is on leave this month.</p>}
      </Card>
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.LeaveView}><LeaveCalendarPage /></RequirePermission>;
}
