'use client';

import { CalendarPlus, Search } from 'lucide-react';
import Link from 'next/link';
import { useMemo, useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Input } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { AssignShiftModal, EndAssignmentModal } from '@/features/shifts/components/assignment-dialogs';
import { ShiftTabs } from '@/features/shifts/components/shift-tabs';
import { useRoster } from '@/features/shifts/hooks/useShifts';
import { formatShiftTimes } from '@/features/shifts/time';
import type { RosterRow } from '@/features/shifts/types';
import { currentMonth, localToday, monthRange } from '@/lib/dates';

export default function RosterPage() {
  const [month, setMonth] = useState(currentMonth());
  const [search, setSearch] = useState('');
  const { year, month: m } = monthRange(month);
  const { data, error, isLoading, mutate } = useRoster(year, m);
  const canManage = useHasPermission(Permissions.ShiftsManage);
  const [assigning, setAssigning] = useState(false);
  const [ending, setEnding] = useState<RosterRow | null>(null);
  const today = localToday();

  const rows = useMemo(() => {
    const term = search.trim().toLowerCase();
    if (!term) return data;
    return data?.filter((r) => [r.employeeName, r.employeeCode, r.shiftName, r.departmentName ?? ''].some((v) => v.toLowerCase().includes(term)));
  }, [data, search]);

  const columns: Column<RosterRow>[] = [
    {
      key: 'employee',
      header: 'Employee',
      cell: (r) => (
        <div className="min-w-0">
          <Link href={`/app/employees/${r.employeeId}`} className="font-medium text-slate-900 hover:underline dark:text-slate-100" onClick={(e) => e.stopPropagation()}>{r.employeeName}</Link>
          <p className="truncate text-xs text-slate-500">{r.employeeCode}{r.departmentName ? ` · ${r.departmentName}` : ''}</p>
        </div>
      ),
    },
    {
      key: 'shift',
      header: 'Shift',
      cell: (r) => (
        <div>
          <p className="font-medium text-slate-900 dark:text-slate-100">{r.shiftName}</p>
          <p className="text-xs tabular-nums text-slate-500">{formatShiftTimes(r)}</p>
        </div>
      ),
    },
    { key: 'from', header: 'From', cell: (r) => formatDate(r.effectiveFrom) },
    { key: 'to', header: 'Until', cell: (r) => (r.effectiveTo ? formatDate(r.effectiveTo) : <Badge tone="success">Ongoing</Badge>) },
    {
      key: 'actions',
      header: '',
      className: 'w-32 text-right',
      cell: (r) =>
        canManage && (!r.effectiveTo || r.effectiveTo >= today) ? (
          <div className="text-right"><Button size="sm" variant="ghost" onClick={() => setEnding(r)}>End</Button></div>
        ) : null,
    },
  ];

  return (
    <>
      <PageHeader
        title="Shifts"
        description="Who works which shift. An employee without a shift is never marked late."
        actions={canManage && <Button onClick={() => setAssigning(true)}><CalendarPlus className="h-4 w-4" /> Assign shift</Button>}
      />
      <ShiftTabs />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <label className="text-sm">
            <span className="mb-1 block text-xs font-medium text-slate-500">Month</span>
            <Input type="month" aria-label="Month" value={month} onChange={(e) => e.target.value && setMonth(e.target.value)} className="w-44" />
          </label>
          <div className="relative min-w-60 flex-1 max-w-md">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Filter roster" placeholder="Filter by employee, department or shift" className="pl-9" value={search} onChange={(e) => setSearch(e.target.value)} />
          </div>
        </div>
        <DataTable
          columns={columns}
          rows={rows}
          rowKey={(r) => String(r.assignmentId)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          empty={<EmptyState title={search ? 'No assignments match' : 'No shifts assigned in this month'} description={search ? undefined : canManage ? 'Use "Assign shift" to give employees a shift.' : undefined} />}
        />
        {rows && rows.length > 0 && <p className="border-t border-slate-200 px-5 py-3 text-xs text-slate-500 dark:border-slate-800">{rows.length} {rows.length === 1 ? 'assignment' : 'assignments'}. An employee is listed once per shift they had during the month.</p>}
      </Card>
      <AssignShiftModal open={assigning} onOpenChange={setAssigning} />
      <EndAssignmentModal row={ending} onOpenChange={(v) => !v && setEnding(null)} />
    </>
  );
}
