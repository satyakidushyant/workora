'use client';

import { Plus } from 'lucide-react';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { useSessionStore } from '@workora/shared/store/session.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { ApplyLeaveModal } from '@/features/leave/components/apply-leave-modal';
import { LeaveDecisionModal, type LeaveAction } from '@/features/leave/components/decision-modal';
import { LeaveStatusCell } from '@/features/leave/components/leave-status';
import { LeaveTabs } from '@/features/leave/components/leave-tabs';
import { formatDays, formatLeaveRange } from '@/features/leave/format';
import { useLeaveRequests } from '@/features/leave/hooks/useLeave';
import { isPending, LeaveStatus, type LeaveRequest, type LeaveStatusCode } from '@/features/leave/types';

const PAGE_SIZE = 20;

function LeaveRequestsPage() {
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('1');
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const { data, error, isLoading, mutate } = useLeaveRequests({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: status ? (Number(status) as LeaveStatusCode) : undefined,
    fromDate: fromDate || undefined, toDate: toDate || undefined,
  });
  const myEmployeeId = useSessionStore((s) => s.me?.employeeId ?? null);
  const canApprove = useHasPermission(Permissions.LeaveApprove);
  const canManage = useHasPermission(Permissions.LeaveManage);
  const [applyOpen, setApplyOpen] = useState(false);
  const [decision, setDecision] = useState<{ request: LeaveRequest; action: LeaveAction } | null>(null);
  const resetPage = <T,>(set: (v: T) => void) => (v: T) => { set(v); setPage(1); };

  const columns: Column<LeaveRequest>[] = [
    {
      key: 'employee',
      header: 'Employee',
      cell: (r) => (
        <div className="min-w-0">
          <p className="truncate font-medium text-slate-900 dark:text-slate-100">{r.employeeName ?? '—'}</p>
          <p className="truncate text-xs text-slate-500">{r.employeeCode}</p>
        </div>
      ),
    },
    { key: 'type', header: 'Leave', cell: (r) => <div><p>{r.leaveTypeName ?? '—'}</p><p className="text-xs text-slate-500">{formatDays(r.daysCount)}</p></div> },
    { key: 'dates', header: 'Dates', cell: (r) => <span className="whitespace-nowrap">{formatLeaveRange(r.startDate, r.endDate)}</span> },
    { key: 'reason', header: 'Reason', cell: (r) => <span className="line-clamp-2 max-w-xs text-sm">{r.reason}</span> },
    { key: 'status', header: 'Status', cell: (r) => <LeaveStatusCell request={r} /> },
    {
      key: 'actions',
      header: '',
      className: 'w-56 text-right',
      cell: (r) => {
        if (!canApprove) return null;
        const own = myEmployeeId != null && r.employeeId === myEmployeeId;
        return (
          <div className="flex justify-end gap-1">
            {(isPending(r.status) || r.status === 3) && <Button size="sm" variant="ghost" onClick={() => setDecision({ request: r, action: 'cancel' })}>Cancel</Button>}
            {isPending(r.status) && !own && (
              <>
                <Button size="sm" variant="ghost" onClick={() => setDecision({ request: r, action: 'reject' })}>Reject</Button>
                <Button size="sm" onClick={() => setDecision({ request: r, action: 'approve' })}>Approve</Button>
              </>
            )}
          </div>
        );
      },
    },
  ];

  return (
    <>
      <PageHeader
        title="Leave"
        description="Leave requests of the active company, newest first."
        actions={canManage && <Button onClick={() => setApplyOpen(true)}><Plus className="h-4 w-4" /> Apply for an employee</Button>}
      />
      <LeaveTabs />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="lr-status">
            <Select id="lr-status" className="w-52" value={status} onChange={(e) => resetPage(setStatus)(e.target.value)}>
              <option value="">All requests</option>
              {Object.entries(LeaveStatus).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
            </Select>
          </Field>
          <Field label="Starting from" htmlFor="lr-from"><Input id="lr-from" type="date" value={fromDate} onChange={(e) => resetPage(setFromDate)(e.target.value)} /></Field>
          <Field label="Ending by" htmlFor="lr-to"><Input id="lr-to" type="date" value={toDate} onChange={(e) => resetPage(setToDate)(e.target.value)} /></Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(r) => r.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          empty={<EmptyState title={status === '1' || status === '2' ? 'Nothing waiting for a decision' : 'No leave requests'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <ApplyLeaveModal open={applyOpen} onOpenChange={setApplyOpen} forSomeoneElse />
      <LeaveDecisionModal decision={decision} onOpenChange={(v) => !v && setDecision(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.LeaveView}><LeaveRequestsPage /></RequirePermission>;
}
