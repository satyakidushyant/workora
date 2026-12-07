'use client';

import { Plus } from 'lucide-react';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { Alert, EmptyState } from '@workora/shared/components/ui/feedback';
import { Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatDate } from '@workora/shared/lib/utils';
import { useSessionStore } from '@workora/shared/store/session.store';
import { ApplyLeaveModal } from '@/features/leave/components/apply-leave-modal';
import { BalanceCards } from '@/features/leave/components/balance-cards';
import { LeaveDecisionModal, type LeaveAction } from '@/features/leave/components/decision-modal';
import { LeaveStatusCell } from '@/features/leave/components/leave-status';
import { LeaveTabs } from '@/features/leave/components/leave-tabs';
import { formatDays, formatLeaveRange, leaveYearChoices } from '@/features/leave/format';
import { useMyLeaveBalances, useMyLeaveRequests } from '@/features/leave/hooks/useLeave';
import { isPending, type LeaveRequest } from '@/features/leave/types';
import { localToday } from '@/lib/dates';

const PAGE_SIZE = 10;

function MyLeavePage() {
  // null: the current leave year, which the server works out from the company's settings.
  const [year, setYear] = useState<number | null>(null);
  const [page, setPage] = useState(1);
  const linked = useSessionStore((s) => s.me?.employeeId != null);
  const balances = useMyLeaveBalances(linked ? (year ?? 0) : null);
  const { data, error, isLoading, mutate } = useMyLeaveRequests({ pageNumber: page, pageSize: PAGE_SIZE });
  const [applyOpen, setApplyOpen] = useState(false);
  const [decision, setDecision] = useState<{ request: LeaveRequest; action: LeaveAction } | null>(null);
  const today = localToday();
  const choices = leaveYearChoices(today, balances.data?.[0]?.yearStartMonth ?? 1);

  const columns: Column<LeaveRequest>[] = [
    { key: 'type', header: 'Leave', cell: (r) => <div><p className="font-medium text-slate-900 dark:text-slate-100">{r.leaveTypeName ?? '—'}</p><p className="text-xs text-slate-500">{formatDays(r.daysCount)}</p></div> },
    { key: 'dates', header: 'Dates', cell: (r) => <span className="whitespace-nowrap">{formatLeaveRange(r.startDate, r.endDate)}</span> },
    { key: 'reason', header: 'Reason', cell: (r) => <span className="line-clamp-2 max-w-xs text-sm">{r.reason}</span> },
    { key: 'applied', header: 'Applied', cell: (r) => formatDate(r.createdAt, 'dd MMM yyyy') },
    { key: 'status', header: 'Status', cell: (r) => <LeaveStatusCell request={r} /> },
    {
      key: 'actions',
      header: '',
      className: 'w-28 text-right',
      // Approved leave can be cancelled by the employee only before it starts.
      cell: (r) => (isPending(r.status) || (r.status === 3 && r.startDate > today)
        ? <Button size="sm" variant="ghost" onClick={() => setDecision({ request: r, action: 'cancel' })}>Cancel</Button>
        : null),
    },
  ];

  return (
    <>
      <PageHeader
        title="Leave"
        description="Your balances and requests."
        actions={linked && <Button onClick={() => setApplyOpen(true)}><Plus className="h-4 w-4" /> Apply for leave</Button>}
      />
      <LeaveTabs />
      {!linked ? (
        <Alert tone="info" title="No employee record">Your user account is not linked to an employee, so you cannot apply for leave here.</Alert>
      ) : (
        <div className="space-y-6">
          <section aria-labelledby="balances-title" className="space-y-3">
            <div className="flex items-center justify-between">
              <h2 id="balances-title" className="text-sm font-semibold text-slate-900 dark:text-slate-100">Balance</h2>
              <Select aria-label="Year" className="w-28" value={year ?? balances.data?.[0]?.year ?? choices[1]?.value} onChange={(e) => setYear(Number(e.target.value))}>
                {choices.map((y) => <option key={y.value} value={y.value}>{y.label}</option>)}
              </Select>
            </div>
            {balances.error ? <p className="text-sm text-red-600">{balances.error.message}</p> : <BalanceCards balances={balances.data} loading={balances.isLoading} />}
          </section>
          <Card>
            <CardHeader title="My requests" />
            <DataTable
              columns={columns}
              rows={data?.items}
              rowKey={(r) => r.uuid}
              loading={isLoading}
              error={error?.message}
              onRetry={() => mutate()}
              empty={<EmptyState title="No leave requests yet" description="Use “Apply for leave” to send one." />}
            />
            {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
          </Card>
        </div>
      )}
      <ApplyLeaveModal open={applyOpen} onOpenChange={setApplyOpen} forSomeoneElse={false} />
      <LeaveDecisionModal decision={decision} onOpenChange={(v) => !v && setDecision(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.LeaveApply}><MyLeavePage /></RequirePermission>;
}
