'use client';

import { useMemo, useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Input } from '@workora/shared/components/ui/input';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatDate } from '@workora/shared/lib/utils';
import { AttendanceBadge, CorrectionBadge } from '@/features/attendance/components/attendance-status';
import { formatCheckOut, formatHours, formatTime, isOpenCorrection } from '@/features/attendance/format';
import type { AttendanceRecord, Correction } from '@/features/attendance/types';
import { CorrectionModal } from '@/features/my/components/correction-modal';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee, useMyAttendance, useMyAttendanceSummary, useMyCorrections, useMyProfile } from '@/features/my/hooks/useMy';
import { currentMonth, daysBetween, localToday, monthRange } from '@/lib/dates';

interface DayRow { date: string; record: AttendanceRecord | null }
const PAGE_SIZE = 10;

function MyAttendance() {
  const [month, setMonth] = useState(currentMonth());
  const [page, setPage] = useState(1);
  const { year, month: m, start, end } = monthRange(month);
  const today = localToday();
  const lastDay = end < today ? end : today;
  const { data: profile } = useMyProfile(true);
  const { data: summary } = useMyAttendanceSummary(true, year, m);
  const { data: records, error, isLoading, mutate } = useMyAttendance(true, start, end);
  const corrections = useMyCorrections(true, { pageNumber: page, pageSize: PAGE_SIZE });
  const [fixing, setFixing] = useState<AttendanceRecord | null>(null);
  // Only the first page is checked; a pending request older than that is rare and the server refuses a second one anyway.
  const pendingFor = new Set((corrections.data?.items ?? []).filter(isOpenCorrection).map((c) => c.attendanceRecordId));

  const rows = useMemo<DayRow[] | undefined>(() => {
    if (!records || !profile) return undefined;
    const from = profile.hireDate > start ? profile.hireDate : start;
    const to = profile.terminationDate && profile.terminationDate < lastDay ? profile.terminationDate : lastDay;
    if (from > to) return [];
    const byDate = new Map(records.map((r) => [r.attendanceDate, r]));
    return daysBetween(from, to).reverse().map((date) => ({ date, record: byDate.get(date) ?? null }));
  }, [records, profile, start, lastDay]);

  const columns: Column<DayRow>[] = [
    { key: 'date', header: 'Day', cell: (r) => <span className="tabular-nums">{formatDate(r.date, 'EEE dd MMM')}</span> },
    { key: 'shift', header: 'Shift', cell: (r) => r.record?.shiftName ?? '—' },
    { key: 'in', header: 'In', cell: (r) => <span className="tabular-nums">{formatTime(r.record?.checkInTime)}</span> },
    { key: 'out', header: 'Out', cell: (r) => <span className="tabular-nums">{formatCheckOut(r.record?.checkOutTime, r.date)}</span> },
    { key: 'hours', header: 'Worked', cell: (r) => <span className="tabular-nums">{formatHours(r.record?.workingHours)}</span> },
    { key: 'status', header: 'Status', cell: (r) => <AttendanceBadge status={r.record?.status ?? null} /> },
    {
      key: 'actions',
      header: '',
      className: 'w-36 text-right',
      cell: (r) => {
        if (!r.record) return <span className="text-xs text-slate-400" title="There is no record to correct. Ask HR to mark this day.">No record</span>;
        if (pendingFor.has(r.record.id)) return <span className="text-xs text-slate-500">Fix requested</span>;
        return <Button size="sm" variant="ghost" onClick={() => setFixing(r.record)}>Ask to fix</Button>;
      },
    },
  ];

  const correctionColumns: Column<Correction>[] = [
    { key: 'date', header: 'Day', cell: (c) => formatDate(c.attendanceDate, 'EEE dd MMM') },
    {
      key: 'requested',
      header: 'Asked for',
      cell: (c) => <span className="tabular-nums">{formatTime(c.requestedCheckInTime ?? c.originalCheckInTime)} – {formatCheckOut(c.requestedCheckOutTime ?? c.originalCheckOutTime, c.attendanceDate)}</span>,
    },
    { key: 'reason', header: 'Reason', cell: (c) => <span className="line-clamp-2 max-w-xs text-sm">{c.reason}</span> },
    { key: 'status', header: 'Status', cell: (c) => <div><CorrectionBadge status={c.status} />{c.approverRemarks && <p className="mt-1 max-w-48 truncate text-xs text-slate-500" title={c.approverRemarks}>{c.approverRemarks}</p>}</div> },
  ];

  return (
    <>
      <PageHeader
        title="My attendance"
        description="Your days, hours and correction requests."
        actions={<Input type="month" aria-label="Month" value={month} max={currentMonth()} onChange={(e) => e.target.value && setMonth(e.target.value)} className="w-44" />}
      />
      <div className="space-y-6">
        <div className="grid grid-cols-2 gap-4 md:grid-cols-3 xl:grid-cols-6">
          <Stat label="Present" value={summary?.presentDays ?? '—'} />
          <Stat label="Late" value={summary?.lateDays ?? '—'} />
          <Stat label="Half days" value={summary?.halfDays ?? '—'} />
          <Stat label="Absent" value={summary?.absentDays ?? '—'} />
          <Stat label="On leave" value={summary?.leaveDays ?? '—'} />
          <Stat label="Worked" value={summary ? formatHours(summary.totalHoursWorked) : '—'} hint={summary?.totalOvertimeHours ? `${formatHours(summary.totalOvertimeHours)} overtime` : undefined} />
        </div>
        <Card>
          <DataTable
            columns={columns}
            rows={rows}
            rowKey={(r) => r.date}
            loading={isLoading || !profile}
            error={error?.message}
            onRetry={() => mutate()}
            empty={<EmptyState title={month > currentMonth() ? 'This month has not started' : 'You were not employed in this month'} />}
          />
        </Card>
        <Card>
          <CardHeader title="My correction requests" />
          <DataTable
            columns={correctionColumns}
            rows={corrections.data?.items}
            rowKey={(c) => c.uuid}
            loading={corrections.isLoading}
            error={corrections.error?.message}
            onRetry={() => corrections.mutate()}
            empty={<EmptyState title="No correction requests" description="Use “Ask to fix” on a day with wrong times." />}
          />
          {corrections.data && <Pagination page={page} pageSize={PAGE_SIZE} total={corrections.data.totalCount} onPage={setPage} />}
        </Card>
      </div>
      <CorrectionModal record={fixing} onOpenChange={(v) => !v && setFixing(null)} />
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Attendance}>
      <RequirePermission permission={Permissions.AttendanceSelf}>
        {linked ? <MyAttendance /> : <><PageHeader title="My attendance" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
