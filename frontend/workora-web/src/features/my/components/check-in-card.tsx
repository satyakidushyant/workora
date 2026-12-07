'use client';

import { LogIn, LogOut } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { AttendanceBadge } from '@/features/attendance/components/attendance-status';
import { formatCheckOut, formatHours, formatTime } from '@/features/attendance/format';
import { localToday } from '@/lib/dates';
import { useMyToday, useRefreshMine } from '../hooks/useMy';
import { myService } from '../services/my.service';
import { SelfServiceMessages } from '@/features/my/messages';

/** Today's check-in and check-out for the signed-in employee. */
export function CheckInCard({ canPunch }: { canPunch: boolean }) {
  const { data: record, error, isLoading, mutate } = useMyToday(canPunch);
  const refresh = useRefreshMine();
  const [busy, setBusy] = useState(false);

  const punch = async (action: 'in' | 'out') => {
    setBusy(true);
    try {
      const r = action === 'in' ? await myService.checkIn() : await myService.checkOut();
      toast.success(action === 'in' ? SelfServiceMessages.CheckedInAt(formatTime(r.checkInTime)) : SelfServiceMessages.CheckedOutAt(formatTime(r.checkOutTime)),
        action === 'in' && r.status === 2 ? SelfServiceMessages.MarkedLateForYourShift
          : action === 'out' && r.status === 3 ? SelfServiceMessages.CountsAsHalfDay
            : action === 'out' && r.status === 4 ? SelfServiceMessages.CountsAsAbsent : undefined);
      await refresh();
    } catch (e) {
      toast.error(action === 'in' ? SelfServiceMessages.CouldNotCheckIn : SelfServiceMessages.CouldNotCheckOut, ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  const checkedIn = !!record?.checkInTime;
  const checkedOut = !!record?.checkOutTime;
  // A night shift started yesterday shows yesterday's date.
  const fromYesterday = !!record && record.attendanceDate !== localToday();

  return (
    <Card className="p-5">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h2 className="text-sm font-semibold text-slate-900 dark:text-slate-100">{fromYesterday ? `Shift of ${formatDate(record!.attendanceDate, 'EEE dd MMM')}` : 'Today'}</h2>
          <p className="text-xs text-slate-500">{record?.shiftName ? `${record.shiftName} shift` : 'No shift assigned'}</p>
        </div>
        {record && <AttendanceBadge status={record.status} />}
      </div>
      {!canPunch ? (
        <p className="mt-4 text-sm text-slate-500">Your role does not include checking in here.</p>
      ) : isLoading && !record ? (
        <Skeleton className="mt-4 h-16" />
      ) : error ? (
        <p className="mt-4 text-sm text-red-600">{error.message} <button type="button" className="underline" onClick={() => mutate()}>Try again</button></p>
      ) : (
        <>
          <dl className="mt-4 grid grid-cols-3 gap-3 text-sm">
            <div><dt className="text-xs text-slate-500">In</dt><dd className="text-lg font-semibold tabular-nums">{formatTime(record?.checkInTime)}</dd></div>
            <div><dt className="text-xs text-slate-500">Out</dt><dd className="text-lg font-semibold tabular-nums">{record ? formatCheckOut(record.checkOutTime, record.attendanceDate) : '—'}</dd></div>
            <div><dt className="text-xs text-slate-500">Worked</dt><dd className="text-lg font-semibold tabular-nums">{formatHours(record?.workingHours)}</dd></div>
          </dl>
          <div className="mt-4">
            {!checkedIn && <Button onClick={() => punch('in')} loading={busy}><LogIn className="h-4 w-4" /> Check in</Button>}
            {checkedIn && !checkedOut && <Button onClick={() => punch('out')} loading={busy}><LogOut className="h-4 w-4" /> Check out</Button>}
            {checkedOut && (
              <p className="text-sm text-slate-600 dark:text-slate-400">
                Done for the day. Left later than this?{' '}
                <button type="button" className="font-medium text-brand-700 underline dark:text-brand-300" disabled={busy} onClick={() => punch('out')}>Check out again</button>
              </p>
            )}
          </div>
        </>
      )}
    </Card>
  );
}
