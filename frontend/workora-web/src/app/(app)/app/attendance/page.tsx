'use client';

import { ChevronLeft, ChevronRight, Search } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { formatDate, formatNumber } from '@workora/shared/lib/utils';
import { AttendanceBadge } from '@/features/attendance/components/attendance-status';
import { AttendanceTabs } from '@/features/attendance/components/attendance-tabs';
import { MarkAttendanceModal, type MarkTarget } from '@/features/attendance/components/mark-attendance-modal';
import { PunchDetails } from '@/features/attendance/components/punch-details';
import { formatCheckOut, formatHours, formatTime } from '@/features/attendance/format';
import { AttendanceMessages } from '@/features/attendance/messages';
import { useDailyAttendance, useLiveAttendance } from '@/features/attendance/hooks/useAttendance';
import type { DailyRow } from '@/features/attendance/types';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { localToday, shiftDate } from '@/lib/dates';

const PAGE_SIZE = 25;

function TodayCounts() {
  const { data } = useLiveAttendance(true);
  if (!data) return null;
  const marked = data.presentCount + data.lateCount + data.absentCount + data.onLeaveCount;
  return (
    <div className="mb-4 grid grid-cols-2 gap-4 lg:grid-cols-5">
      <Stat label="Present" value={formatNumber(data.presentCount)} />
      <Stat label="Late" value={formatNumber(data.lateCount)} />
      <Stat label="On leave" value={formatNumber(data.onLeaveCount)} />
      <Stat label="Absent" value={formatNumber(data.absentCount)} />
      <Stat label="Not marked yet" value={formatNumber(Math.max(0, data.totalHeadcount - marked))} hint={`of ${formatNumber(data.totalHeadcount)} employees`} />
    </div>
  );
}

export default function DailyAttendancePage() {
  const router = useRouter();
  const today = localToday();
  const [date, setDate] = useState(today);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [departmentId, setDepartmentId] = useState('');
  const searchTerm = useDebounce(search.trim());
  const { data: departments } = useLookup('departments');
  const { data, error, isLoading, mutate } = useDailyAttendance({
    date,
    pageNumber: page,
    pageSize: PAGE_SIZE,
    searchTerm: searchTerm || undefined,
    departmentId: departmentId ? Number(departmentId) : undefined,
  });
  const canMark = useHasPermission(Permissions.AttendanceManage);
  const [marking, setMarking] = useState<MarkTarget | null>(null);
  const goTo = (d: string) => { setDate(d > today ? today : d); setPage(1); };

  const columns: Column<DailyRow>[] = [
    {
      key: 'employee',
      header: 'Employee',
      cell: (r) => (
        <div className="min-w-0">
          <p className="truncate font-medium text-slate-900 dark:text-slate-100">{r.employeeName}</p>
          <p className="truncate text-xs text-slate-500">{r.employeeCode}{r.departmentName ? ` · ${r.departmentName}` : ''}</p>
        </div>
      ),
    },
    { key: 'shift', header: 'Shift', cell: (r) => r.shiftName ?? <span className="text-slate-400">No shift</span> },
    { key: 'in', header: 'In', cell: (r) => (
      <span className="tabular-nums">{formatTime(r.checkInTime)}
        {r.lateMinutes > 0 && <span className="block text-xs text-amber-700 dark:text-amber-400">{AttendanceMessages.Late(formatHours(r.lateMinutes / 60))}</span>}
        <PunchDetails row={r} side="in" recordId={r.recordId} name={r.employeeName} /></span>
    ) },
    { key: 'out', header: 'Out', cell: (r) => (
      <span className="tabular-nums">{formatCheckOut(r.checkOutTime, date)}
        {r.earlyExitMinutes > 0 && <span className="block text-xs text-amber-700 dark:text-amber-400">{AttendanceMessages.LeftEarly(formatHours(r.earlyExitMinutes / 60))}</span>}
        <PunchDetails row={r} side="out" recordId={r.recordId} name={r.employeeName} /></span>
    ) },
    { key: 'hours', header: 'Worked', cell: (r) => <span className="tabular-nums">{formatHours(r.workingHours)}{r.overtimeHours > 0 ? <span className="ml-1 text-xs text-slate-500">(+{formatHours(r.overtimeHours)} OT)</span> : null}</span> },
    { key: 'status', header: 'Status', cell: (r) => <AttendanceBadge status={r.status} /> },
    {
      key: 'actions',
      header: '',
      className: 'w-24 text-right',
      cell: (r) =>
        canMark ? (
          <div className="text-right" onClick={(e) => e.stopPropagation()}>
            <Button size="sm" variant="ghost" onClick={() => setMarking({ employeeId: r.employeeId, employeeName: r.employeeName, date, status: r.status, checkInTime: r.checkInTime, checkOutTime: r.checkOutTime, remarks: r.remarks })}>
              {r.status == null ? 'Mark' : 'Edit'}
            </Button>
          </div>
        ) : null,
    },
  ];

  return (
    <>
      <PageHeader title="Attendance" description="Who came in on a day. Open an employee to see their month." />
      <AttendanceTabs />
      <CompanyNote />
      {date === today && <TodayCounts />}
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <div>
            <span className="mb-1 block text-xs font-medium text-slate-500">Date</span>
            <div className="flex items-center gap-1">
              <Button size="icon" variant="ghost" aria-label="Previous day" onClick={() => goTo(shiftDate(date, -1))}><ChevronLeft className="h-4 w-4" /></Button>
              <Input type="date" aria-label="Date" value={date} max={today} onChange={(e) => e.target.value && goTo(e.target.value)} className="w-40" />
              <Button size="icon" variant="ghost" aria-label="Next day" disabled={date >= today} onClick={() => goTo(shiftDate(date, 1))}><ChevronRight className="h-4 w-4" /></Button>
              {date !== today && <Button size="sm" variant="ghost" onClick={() => goTo(today)}>Today</Button>}
            </div>
          </div>
          <div className="relative min-w-60 flex-1 max-w-sm">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Search employees" placeholder="Search by name or code" className="pl-9" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </div>
          <Select aria-label="Department" className="w-48" value={departmentId} onChange={(e) => { setDepartmentId(e.target.value); setPage(1); }}>
            <option value="">All departments</option>
            {departments?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(r) => r.employeeUuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(r) => router.push(`/app/attendance/employees/${r.employeeId}?month=${date.slice(0, 7)}`)}
          empty={<EmptyState title={searchTerm || departmentId ? 'No employees match' : 'No employees on this day'} description={`Nobody was employed on ${formatDate(date)}, or nobody matches the filters.`} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <MarkAttendanceModal target={marking} onOpenChange={(v) => !v && setMarking(null)} />
    </>
  );
}
