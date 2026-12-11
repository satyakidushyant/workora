'use client';

import { CalendarCheck2, CalendarOff, Clock3, Hourglass, LogIn, MapPin, Palmtree, SunMedium, UserX } from 'lucide-react';
import { useMemo, useState, type ComponentType } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { SegmentedControl } from '@workora/shared/components/ui/controls';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { AttendanceBadge, CorrectionBadge } from '@/features/attendance/components/attendance-status';
import { formatCheckOut, formatHours, formatTime, isOpenCorrection } from '@/features/attendance/format';
import { AttendanceMessages } from '@/features/attendance/messages';
import type { AttendanceRecord, Correction } from '@/features/attendance/types';
import type { CalendarDay } from '@/features/my/calendar';
import { AttendanceCalendar } from '@/features/my/components/attendance-calendar';
import { CorrectionModal } from '@/features/my/components/correction-modal';
import { MonthNav } from '@/features/my/components/month-nav';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee, useMyAttendance, useMyAttendanceCalendar, useMyAttendanceSummary, useMyCorrections, useMyProfile } from '@/features/my/hooks/useMy';
import { myService } from '@/features/my/services/my.service';
import { currentMonth, daysBetween, localToday, monthRange } from '@/lib/dates';

interface DayRow { date: string; record: AttendanceRecord | null }
const PAGE_SIZE = 10;
type View = 'calendar' | 'list';

/** A count with a tinted icon and a thin coloured line along the bottom. */
function Tile({ icon: Icon, label, value, tone, hint }: { icon: ComponentType<{ className?: string }>; label: string; value: number | string; tone: string; hint?: string }) {
  const [icon, line] = tone.split('|') as [string, string];
  return (
    <div className="relative overflow-hidden glass rounded-3xl p-4">
      <div className="flex items-center gap-3">
        <span className={cn('flex h-10 w-10 shrink-0 items-center justify-center rounded-2xl', icon)}><Icon className="h-5 w-5" /></span>
        <div className="min-w-0">
          <p className="text-2xl font-light tabular-nums leading-none text-slate-900 dark:text-slate-50">{value}</p>
          <p className="mt-1 truncate text-xs text-slate-500" title={hint}>{label}{hint ? ` · ${hint}` : ''}</p>
        </div>
      </div>
      <span className={cn('absolute inset-x-4 bottom-0 h-0.5 rounded-full', line)} aria-hidden />
    </div>
  );
}

const TONES = {
  present: 'bg-emerald-500/10 text-emerald-600 dark:text-emerald-300|bg-emerald-500/70',
  late: 'bg-amber-500/10 text-amber-600 dark:text-amber-300|bg-amber-500/70',
  halfDay: 'bg-violet-500/10 text-violet-600 dark:text-violet-300|bg-violet-500/70',
  absent: 'bg-red-500/10 text-red-600 dark:text-red-300|bg-red-500/70',
  leave: 'bg-sky-500/10 text-sky-600 dark:text-sky-300|bg-sky-500/70',
  field: 'bg-orange-500/10 text-orange-600 dark:text-orange-300|bg-orange-500/70',
  holiday: 'bg-pink-500/10 text-pink-600 dark:text-pink-300|bg-pink-500/70',
  worked: 'bg-slate-500/10 text-slate-600 dark:text-slate-300|bg-slate-400/70',
};

function MyAttendance() {
  const [month, setMonth] = useState(currentMonth());
  const [page, setPage] = useState(1);
  const [view, setView] = useState<View>('calendar');
  const { year, month: m, start, end } = monthRange(month);
  const today = localToday();
  const lastDay = end < today ? end : today;
  const { data: profile } = useMyProfile(true);
  const { data: summary } = useMyAttendanceSummary(true, year, m);
  const calendar = useMyAttendanceCalendar(true, year, m);
  const t = calendar.data?.totals;
  const { data: records, error, isLoading, mutate } = useMyAttendance(true, start, end);
  const corrections = useMyCorrections(true, { pageNumber: page, pageSize: PAGE_SIZE });
  const [fixing, setFixing] = useState<AttendanceRecord | null>(null);
  const [withdrawing, setWithdrawing] = useState<Correction | null>(null);
  // Only the first page is checked; a pending request older than that is rare and the server refuses a second one anyway.
  const pendingFor = new Set((corrections.data?.items ?? []).filter(isOpenCorrection).map((c) => c.attendanceRecordId));

  const pickDay = (d: CalendarDay) => {
    const record = records?.find((r) => r.attendanceDate === d.date);
    if (!record) toast.info(d.status === 'absent' ? 'There is no record to correct. Ask HR to mark this day.' : `${formatDate(d.date, 'EEE dd MMM')}: nothing to correct.`);
    else if (pendingFor.has(record.id)) toast.info('You already asked to fix this day.');
    else setFixing(record);
  };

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
    { key: 'actions', header: '', cell: (c) => isOpenCorrection(c) ? <Button size="sm" variant="ghost" onClick={() => setWithdrawing(c)}>Withdraw</Button> : null },
  ];

  return (
    <>
      <PageHeader
        title="My attendance"
        description="Your days, hours and correction requests."
        actions={<MonthNav value={month} max={currentMonth()} onChange={(v) => { setMonth(v); setPage(1); }} />}
      />
      <div className="space-y-6">
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-4 xl:grid-cols-8">
          <Tile icon={LogIn} label="Present" value={t?.present ?? '—'} tone={TONES.present} />
          <Tile icon={Clock3} label="Late" value={t?.late ?? '—'} tone={TONES.late} />
          <Tile icon={SunMedium} label="Half days" value={t?.halfDay ?? '—'} tone={TONES.halfDay} />
          <Tile icon={UserX} label="Absent" value={t?.absent ?? '—'} tone={TONES.absent} />
          <Tile icon={Palmtree} label="On leave" value={t?.leave ?? '—'} tone={TONES.leave} />
          <Tile icon={MapPin} label="Field visits" value={t?.field ?? '—'} tone={TONES.field} />
          <Tile icon={CalendarOff} label="Holidays" value={t?.holiday ?? '—'} tone={TONES.holiday} />
          <Tile icon={Hourglass} label="Worked" value={summary ? formatHours(summary.totalHoursWorked) : '—'} tone={TONES.worked}
            hint={summary?.totalOvertimeHours ? `${formatHours(summary.totalOvertimeHours)} overtime` : undefined} />
        </div>
        <div className="flex items-center justify-between gap-3">
          <SegmentedControl label="View" value={view} onChange={setView} size="sm"
            options={[{ value: 'calendar', label: <span className="inline-flex items-center gap-1.5"><CalendarCheck2 className="h-3.5 w-3.5" />Calendar</span> }, { value: 'list', label: 'List' }]} />
          {view === 'calendar' && <p className="hidden text-xs text-slate-500 sm:block">Click a day with wrong times to ask for a fix.</p>}
        </div>
        {view === 'calendar' && <AttendanceCalendar data={calendar.data} loading={calendar.isLoading} error={calendar.error?.message} onRetry={() => calendar.mutate()} onPick={pickDay} />}
        {view === 'list' && <Card>
          <DataTable
            columns={columns}
            rows={rows}
            rowKey={(r) => r.date}
            loading={isLoading || !profile}
            error={error?.message}
            onRetry={() => mutate()}
            empty={<EmptyState title={month > currentMonth() ? 'This month has not started' : 'You were not employed in this month'} />}
          />
        </Card>}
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
      <ConfirmModal
        open={!!withdrawing}
        onOpenChange={(v) => !v && setWithdrawing(null)}
        title="Withdraw this correction request?"
        description={withdrawing ? `For ${formatDate(withdrawing.attendanceDate, 'EEE dd MMM')}. Your attendance stays as it is, and you can ask again.` : undefined}
        confirmLabel="Withdraw"
        danger
        onConfirm={async () => {
          try {
            await myService.withdrawCorrection(withdrawing!.id);
            toast.success(AttendanceMessages.CorrectionWithdrawn);
            await corrections.mutate();
          } catch (e) {
            toast.error(ApiError.from(e).message);
            throw e;
          }
        }}
      />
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
