'use client';

import Link from 'next/link';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { formatDate } from '@workora/shared/lib/utils';
import { formatHours } from '@/features/attendance/format';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { OvertimeStatusBadge } from '@/features/overtime/components/overtime-status';
import { ReviewOvertimeModal } from '@/features/overtime/components/review-overtime-modal';
import { timeRange } from '@/features/overtime/format';
import { useOvertimeList } from '@/features/overtime/hooks/useOvertime';
import { OvertimeStatus, type OvertimeRequest, type OvertimeStatusCode } from '@/features/overtime/types';
import { currentMonth, monthRange } from '@/lib/dates';

const PAGE_SIZE = 20;

function Overtime() {
  const isHr = useHasPermission(Permissions.OvertimeManage);
  const canSeeRegister = useHasPermission(Permissions.PayrollView);
  const [status, setStatus] = useState('1');
  const [month, setMonth] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const range = month ? monthRange(month) : null;
  const { data, error, isLoading, mutate } = useOvertimeList({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: status ? (Number(status) as OvertimeStatusCode) : undefined,
    fromDate: range?.start, toDate: range?.end, searchTerm: searchTerm || undefined,
  });
  const [open, setOpen] = useState<OvertimeRequest | null>(null);

  const columns: Column<OvertimeRequest>[] = [
    { key: 'emp', header: 'Employee', cell: (o) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{o.employeeName}</span><span className="block text-xs text-slate-500">{o.employeeCode}</span></span>
    ) },
    { key: 'date', header: 'Date', cell: (o) => formatDate(o.overtimeDate) },
    { key: 'time', header: 'Time', cell: (o) => <span className="tabular-nums">{timeRange(o)}</span> },
    { key: 'hours', header: 'Hours', className: 'text-right', cell: (o) => <span className="tabular-nums">{formatHours(o.hours)}</span> },
    { key: 'reason', header: 'For', cell: (o) => <span className="line-clamp-1 max-w-xs">{o.reason}</span> },
    { key: 'status', header: 'Status', cell: (o) => <OvertimeStatusBadge status={o.status} /> },
  ];

  return (
    <>
      <PageHeader title="Overtime"
        actions={canSeeRegister ? <Link href="/app/overtime/register" className="text-sm font-medium text-brand-700 hover:underline dark:text-brand-300">Overtime register</Link> : undefined}
        description={isHr ? 'Overtime requests across the company. Approved hours are paid with the next payroll at the overtime rates in Settings.'
          : 'Overtime requests from the people who report to you.'} />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="ot-status">
            <Select id="ot-status" className="w-40" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(OvertimeStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Month" htmlFor="ot-month">
            <Input id="ot-month" type="month" className="w-44" value={month} max={currentMonth()} onChange={(e) => { setMonth(e.target.value); setPage(1); }} />
          </Field>
          <Field label="Search" htmlFor="ot-search">
            <Input id="ot-search" className="w-56" placeholder="Name or code" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
          {data && data.totalCount > 0 && (
            <p className="ml-auto pb-2 text-sm text-slate-600 dark:text-slate-400">
              {data.totalCount} request{data.totalCount === 1 ? '' : 's'} · <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{formatHours(data.totalHours)}</span>
            </p>
          )}
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(o) => String(o.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={setOpen}
          empty={<EmptyState title="No overtime" description={status === '1' ? 'Nothing waiting for review.' : undefined} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <ReviewOvertimeModal request={open} onOpenChange={(v) => !v && setOpen(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.OvertimeView}><Overtime /></RequirePermission>;
}
