'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { useParams, useRouter, useSearchParams } from 'next/navigation';
import { useMemo, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { Input } from '@workora/shared/components/ui/input';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { AttendanceBadge } from '@/features/attendance/components/attendance-status';
import { MarkAttendanceModal, type MarkTarget } from '@/features/attendance/components/mark-attendance-modal';
import { formatCheckOut, formatHours, formatTime } from '@/features/attendance/format';
import { useAttendanceHistory, useAttendanceSummary } from '@/features/attendance/hooks/useAttendance';
import type { AttendanceRecord } from '@/features/attendance/types';
import { useEmployee } from '@/features/employees/hooks/useEmployees';
import { currentMonth, daysBetween, localToday, monthRange } from '@/lib/dates';

interface DayRow { date: string; record: AttendanceRecord | null }

export default function EmployeeAttendancePage() {
  const params = useParams<{ id: string }>();
  const search = useSearchParams();
  const router = useRouter();
  const id = params.id;
  const initial = search.get('month');
  const [month, setMonth] = useState(initial && /^\d{4}-\d{2}$/.test(initial) ? initial : currentMonth());
  const { year, month: m, start, end } = monthRange(month);
  const today = localToday();
  const lastDay = end < today ? end : today;

  const { data: employee, error: employeeError } = useEmployee(id);
  const { data: summary } = useAttendanceSummary(id, year, m);
  const { data: records, error, isLoading, mutate } = useAttendanceHistory(id, start, end);
  const canMark = useHasPermission(Permissions.AttendanceManage);
  const [marking, setMarking] = useState<MarkTarget | null>(null);

  // One row per day from the 1st (or the joining day) up to today, newest first.
  const rows = useMemo<DayRow[] | undefined>(() => {
    if (!records || !employee) return undefined;
    const from = employee.hireDate > start ? employee.hireDate : start;
    const to = employee.terminationDate && employee.terminationDate < lastDay ? employee.terminationDate : lastDay;
    if (from > to) return [];
    const byDate = new Map(records.map((r) => [r.attendanceDate, r]));
    return daysBetween(from, to).reverse().map((date) => ({ date, record: byDate.get(date) ?? null }));
  }, [records, employee, start, lastDay]);

  if (!isUuid(id)) return <LinkOutOfDate listHref="/app/attendance" listLabel="Daily register" />;

  const changeMonth = (value: string) => {
    setMonth(value);
    router.replace(`/app/attendance/employees/${id}?month=${value}`);
  };

  const columns: Column<DayRow>[] = [
    { key: 'date', header: 'Day', cell: (r) => <span className="tabular-nums">{formatDate(r.date, 'EEE dd MMM')}</span> },
    { key: 'shift', header: 'Shift', cell: (r) => r.record?.shiftName ?? '—' },
    { key: 'in', header: 'In', cell: (r) => <span className="tabular-nums">{formatTime(r.record?.checkInTime)}</span> },
    { key: 'out', header: 'Out', cell: (r) => <span className="tabular-nums">{formatCheckOut(r.record?.checkOutTime, r.date)}</span> },
    { key: 'hours', header: 'Worked', cell: (r) => <span className="tabular-nums">{formatHours(r.record?.workingHours)}</span> },
    { key: 'status', header: 'Status', cell: (r) => <AttendanceBadge status={r.record?.status ?? null} /> },
    { key: 'remarks', header: 'Remarks', cell: (r) => <span className="line-clamp-1 text-xs text-slate-500">{r.record?.remarks ?? ''}</span> },
    {
      key: 'actions',
      header: '',
      className: 'w-24 text-right',
      cell: (r) =>
        canMark && employee ? (
          <div className="text-right">
            <Button size="sm" variant="ghost" onClick={() => setMarking({
              employeeId: id, employeeName: employee.fullName, date: r.date, status: r.record?.status ?? null,
              checkInTime: r.record?.checkInTime ?? null, checkOutTime: r.record?.checkOutTime ?? null, remarks: r.record?.remarks ?? null,
            })}>
              {r.record ? 'Edit' : 'Mark'}
            </Button>
          </div>
        ) : null,
    },
  ];

  return (
    <>
      <div className="mb-4">
        <Link href="/app/attendance" className="inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Daily register</Link>
      </div>
      <PageHeader
        title={employee ? `${employee.fullName}'s attendance` : 'Attendance'}
        description={employee ? `${employee.employeeCode} · ${employee.departmentName ?? ''}` : undefined}
        actions={
          <label className="text-sm">
            <span className="sr-only">Month</span>
            <Input type="month" aria-label="Month" value={month} max={currentMonth()} onChange={(e) => e.target.value && changeMonth(e.target.value)} className="w-44" />
          </label>
        }
      />
      {employeeError ? (
        <Card className="p-6 text-sm text-red-600">{employeeError.message}</Card>
      ) : (
        <>
          <div className="mb-4 grid grid-cols-2 gap-4 md:grid-cols-3 xl:grid-cols-6">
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
              loading={isLoading || !employee}
              error={error?.message}
              onRetry={() => mutate()}
              empty={<p className="px-5 py-10 text-center text-sm text-slate-500">{month > currentMonth() ? 'This month has not started.' : 'The employee was not employed in this month.'}</p>}
            />
          </Card>
        </>
      )}
      <MarkAttendanceModal target={marking} onOpenChange={(v) => !v && setMarking(null)} />
    </>
  );
}
