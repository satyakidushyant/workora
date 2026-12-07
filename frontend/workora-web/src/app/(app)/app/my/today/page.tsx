'use client';

import { CalendarCheck, CalendarDays, UserRound } from 'lucide-react';
import Link from 'next/link';
import type { ReactNode } from 'react';
import { Card, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasModule } from '@workora/shared/hooks/useModule';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { useSessionStore } from '@workora/shared/store/session.store';
import { formatHours } from '@/features/attendance/format';
import { BalanceCards } from '@/features/leave/components/balance-cards';
import { useMyLeaveBalances } from '@/features/leave/hooks/useLeave';
import { CheckInCard } from '@/features/my/components/check-in-card';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee, useMyAttendanceSummary } from '@/features/my/hooks/useMy';
import { currentMonth, monthRange } from '@/lib/dates';

function greeting(hour: number) {
  if (hour < 12) return 'Good morning';
  if (hour < 17) return 'Good afternoon';
  return 'Good evening';
}

function QuickLink({ href, icon, label }: { href: string; icon: ReactNode; label: string }) {
  return (
    <Link href={href} className="flex items-center gap-2 rounded-lg border border-slate-200 px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 dark:border-slate-800 dark:text-slate-300 dark:hover:bg-slate-800/50">
      {icon} {label}
    </Link>
  );
}

export default function MyTodayPage() {
  const firstName = useSessionStore((s) => s.me?.firstName ?? '');
  const linked = useIsEmployee();
  const hasAttendance = useHasModule(ModuleCodes.Attendance);
  const hasLeave = useHasModule(ModuleCodes.LeaveManagement);
  const canPunch = useHasPermission(Permissions.AttendanceSelf);
  const canApply = useHasPermission(Permissions.LeaveApply);
  const { year, month } = monthRange(currentMonth());
  const { data: summary } = useMyAttendanceSummary(linked && hasAttendance && canPunch, year, month);
  const balances = useMyLeaveBalances(linked && hasLeave && canApply ? 0 : null);

  return (
    <>
      <PageHeader title={`${greeting(new Date().getHours())}${firstName ? `, ${firstName}` : ''}`} description="Your day at a glance." />
      {!linked ? (
        <NotLinked />
      ) : (
        <div className="space-y-6">
          <div className="grid gap-4 lg:grid-cols-3">
            {hasAttendance && <div className="lg:col-span-2"><CheckInCard canPunch={canPunch} /></div>}
            <Card className="p-5">
              <h2 className="mb-3 text-sm font-semibold text-slate-900 dark:text-slate-100">Go to</h2>
              <div className="grid gap-2">
                {hasAttendance && canPunch && <QuickLink href="/app/my/attendance" icon={<CalendarCheck className="h-4 w-4" />} label="My attendance" />}
                {hasLeave && canApply && <QuickLink href="/app/leave/my" icon={<CalendarDays className="h-4 w-4" />} label="Apply for leave" />}
                <QuickLink href="/app/my/profile" icon={<UserRound className="h-4 w-4" />} label="My profile" />
              </div>
            </Card>
          </div>
          {hasAttendance && canPunch && (
            <section aria-labelledby="month-title" className="space-y-3">
              <h2 id="month-title" className="text-sm font-semibold text-slate-900 dark:text-slate-100">This month</h2>
              <div className="grid grid-cols-2 gap-4 md:grid-cols-5">
                <Stat label="Present" value={summary?.presentDays ?? '—'} />
                <Stat label="Late" value={summary?.lateDays ?? '—'} />
                <Stat label="Absent" value={summary?.absentDays ?? '—'} />
                <Stat label="On leave" value={summary?.leaveDays ?? '—'} />
                <Stat label="Worked" value={summary ? formatHours(summary.totalHoursWorked) : '—'} />
              </div>
            </section>
          )}
          {hasLeave && canApply && (
            <section aria-labelledby="leave-title" className="space-y-3">
              <h2 id="leave-title" className="text-sm font-semibold text-slate-900 dark:text-slate-100">Leave balance {balances.data?.[0]?.yearName ?? ''}</h2>
              {balances.error ? <p className="text-sm text-red-600">{balances.error.message}</p> : <BalanceCards balances={balances.data} loading={balances.isLoading} />}
            </section>
          )}
        </div>
      )}
    </>
  );
}
