'use client';

import Link from 'next/link';
import useSWR from 'swr';
import { ChevronRight, Download } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardArrow, CardHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasModule } from '@workora/shared/hooks/useModule';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { formatNumber } from '@workora/shared/lib/utils';
import { useSessionStore } from '@workora/shared/store/session.store';
import { BalanceCards } from '@/features/leave/components/balance-cards';
import { useMyLeaveBalances } from '@/features/leave/hooks/useLeave';
import { CheckInCard } from '@/features/my/components/check-in-card';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { formatMoney, periodLabel } from '@/features/payroll/format';
import { payrollService } from '@/features/payroll/services/payroll.service';
import { PaymentStatus } from '@/features/payroll/types';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { visibleRequests } from '../my-requests';
import { dashboardService, type MyDashboard } from '../services/dashboard.service';
import { AnniversariesWidget, AnnouncementsWidget, BirthdaysWidget, HolidaysWidget, OutTodayWidget, RecentLeavesWidget } from './people-widgets';

function PayslipCard({ d }: { d: MyDashboard }) {
  const p = d.latestPayslip;
  return (
    <Card className="flex h-full flex-col">
      <CardHeader title="Latest payslip" description={p ? periodLabel(p.month, p.year) : 'No payslip yet.'}
        actions={<CardArrow href="/app/my/payslips" label="All payslips" />} />
      {p && (
        <div className="flex flex-1 flex-col gap-4 p-6">
          <div>
            <p className="text-sm text-slate-500">Net pay</p>
            <p className="text-4xl font-extralight tracking-tight tabular-nums text-slate-900 dark:text-slate-50">{formatMoney(p.netPay)}</p>
          </div>
          <dl className="grid grid-cols-2 gap-2 text-sm">
            <dt className="text-slate-500">Gross</dt><dd className="text-right tabular-nums">{formatMoney(p.grossPay)}</dd>
            <dt className="text-slate-500">Deductions</dt><dd className="text-right tabular-nums">{formatMoney(p.deductions)}</dd>
          </dl>
          <div className="mt-auto flex items-center justify-between">
            <Badge tone={p.paymentStatus === 2 ? 'success' : p.paymentStatus === 3 ? 'danger' : 'warning'}>{PaymentStatus[p.paymentStatus]}</Badge>
            <Button variant="secondary" size="sm" onClick={() => payrollService.myPayslipPdf(p.id)}>
              <Download className="h-4 w-4" aria-hidden /> PDF
            </Button>
          </div>
        </div>
      )}
    </Card>
  );
}

function RequestsCard({ d }: { d: MyDashboard }) {
  const modules = useSessionStore((s) => s.me?.modules);
  const rows = visibleRequests(d.pending, (code) => !!modules?.includes(code));
  return (
    <Card>
      <CardHeader title="My requests waiting" description={d.pending.total === 0 ? 'Nothing is waiting for a decision.' : `${formatNumber(d.pending.total)} waiting for a decision`} />
      <ul className="p-2">
        {rows.map((r) => {
          const count = d.pending[r.key];
          return (
            <li key={r.key}>
              <Link href={r.href} className="flex items-center justify-between rounded-2xl px-4 py-2.5 text-sm hover:bg-brand-50 dark:hover:bg-white/5">
                <span className={count > 0 ? 'text-slate-900 dark:text-slate-100' : 'text-slate-500'}>{r.label}</span>
                <span className="flex items-center gap-2">
                  {count > 0 ? <Badge tone="warning">{formatNumber(count)}</Badge> : <span className="text-slate-400">0</span>}
                  <ChevronRight className="h-4 w-4 text-slate-400" aria-hidden />
                </span>
              </Link>
            </li>
          );
        })}
      </ul>
    </Card>
  );
}

/** The employee dashboard (FR-AC.11): punch clock, leave balances, latest payslip and the caller's own requests waiting. */
export function EmployeeDashboard() {
  const linked = useIsEmployee();
  const company = useActiveCompanyUuid();
  const hasAttendance = useHasModule(ModuleCodes.Attendance);
  const hasLeave = useHasModule(ModuleCodes.LeaveManagement);
  const hasPayroll = useHasModule(ModuleCodes.Payroll);
  const canPunch = useHasPermission(Permissions.AttendanceSelf);
  const canApply = useHasPermission(Permissions.LeaveApply);
  const canSeePay = useHasPermission(Permissions.PayrollSelf);
  const { data, error, isLoading, mutate } = useSWR(linked ? keys.myDashboard(company) : null, dashboardService.mine);
  const balances = useMyLeaveBalances(linked && hasLeave && canApply ? 0 : null);
  const people = useSWR(linked ? keys.myPeople(company) : null, dashboardService.people);
  const p = people.data;

  if (!linked) return <NotLinked />;
  return (
    <div className="space-y-6">
      <div className="grid gap-5 lg:grid-cols-3">
        {hasAttendance && <div className="lg:col-span-2"><CheckInCard canPunch={canPunch} /></div>}
        {hasPayroll && canSeePay && (error ? null : isLoading || !data ? <Skeleton className="h-48" /> : <PayslipCard d={data} />)}
      </div>
      {error && <ErrorState message={error.message} onRetry={() => mutate()} />}
      {people.error ? <ErrorState message={people.error.message} onRetry={() => people.mutate()} />
        : !p ? <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">{[0, 1, 2].map((i) => <Skeleton key={i} className="h-44" />)}</div>
        : (
          <>
            {p.announcements.length > 0 && <AnnouncementsWidget p={p} />}
            <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
              <BirthdaysWidget p={p} />
              <AnniversariesWidget p={p} />
              <HolidaysWidget p={p} />
            </div>
          </>
        )}
      {hasLeave && canApply && (
        <section aria-labelledby="my-leave-title" className="space-y-3">
          <h2 id="my-leave-title" className="text-lg font-normal tracking-tight text-slate-900 dark:text-slate-100">Leave balance {balances.data?.[0]?.yearName ?? ''}</h2>
          {balances.error ? <p className="text-sm text-red-600">{balances.error.message}</p> : <BalanceCards balances={balances.data} loading={balances.isLoading} />}
        </section>
      )}
      <div className="grid gap-5 lg:grid-cols-2">
        {p && <OutTodayWidget p={p} />}
        {data && <RequestsCard d={data} />}
      </div>
      {p && hasLeave && canApply && <RecentLeavesWidget p={p} />}
    </div>
  );
}
