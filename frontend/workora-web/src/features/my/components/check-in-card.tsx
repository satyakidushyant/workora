'use client';

import { LogIn, LogOut, MapPin } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { AttendanceBadge } from '@/features/attendance/components/attendance-status';
import { formatCheckOut, formatHours, formatTime } from '@/features/attendance/format';
import { captureNote } from '@/features/attendance/punch';
import { coord, currentPosition } from '@/features/field/geo';
import type { Position } from '@/features/field/types';
import { localToday } from '@/lib/dates';
import { useCheckInOptions, useMyToday, useRefreshMine } from '../hooks/useMy';
import { myService, type PunchCaptureInput } from '../services/my.service';
import { SelfServiceMessages } from '@/features/my/messages';
import { PunchDialog } from './punch-dialog';

type Action = 'in' | 'out';

/**
 * Today's check-in and check-out for the signed-in employee. When the company asks for them, the browser's location and a selfie
 * go with each punch (FR-17.1).
 */
export function CheckInCard({ canPunch }: { canPunch: boolean }) {
  const { data: record, error, isLoading, mutate } = useMyToday(canPunch);
  const { data: options } = useCheckInOptions(canPunch);
  const refresh = useRefreshMine();
  const [busy, setBusy] = useState(false);
  const [camera, setCamera] = useState<Action | null>(null);

  const send = async (action: Action, selfie: Blob | null, position: Position | null = null) => {
    setBusy(true);
    try {
      const capture: PunchCaptureInput = { selfie };
      if (options?.location) {
        const p = position ?? await currentPosition();
        capture.latitude = coord(p.latitude);
        capture.longitude = coord(p.longitude);
        capture.accuracy = p.accuracy == null ? null : Math.round(p.accuracy);
      }
      const r = action === 'in' ? await myService.checkIn(capture) : await myService.checkOut(capture);
      toast.success(action === 'in' ? SelfServiceMessages.CheckedInAt(formatTime(r.checkInTime)) : SelfServiceMessages.CheckedOutAt(formatTime(r.checkOutTime)),
        action === 'in' && r.status === 2 ? SelfServiceMessages.MarkedLateForYourShift
          : action === 'out' && r.status === 3 ? SelfServiceMessages.CountsAsHalfDay
            : action === 'out' && r.status === 4 ? SelfServiceMessages.CountsAsAbsent : undefined);
      setCamera(null);
      await refresh();
    } catch (e) {
      toast.error(action === 'in' ? SelfServiceMessages.CouldNotCheckIn : SelfServiceMessages.CouldNotCheckOut, ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  // With a selfie or location the punch screen opens first, showing the camera and the distance from the office.
  const punch = (action: Action) => (options?.selfie || options?.location ? setCamera(action) : void send(action, null));

  const checkedIn = !!record?.checkInTime;
  const checkedOut = !!record?.checkOutTime;
  // A night shift started yesterday shows yesterday's date.
  const fromYesterday = !!record && record.attendanceDate !== localToday();
  const note = captureNote(options);

  return (
    <Card className="h-full p-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h2 className="text-xl font-normal tracking-tight text-slate-900 dark:text-slate-100">{fromYesterday ? `Shift of ${formatDate(record!.attendanceDate, 'EEE dd MMM')}` : 'Today'}</h2>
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
          <dl className="mt-6 grid grid-cols-3 gap-3 text-sm">
            <div><dt className="text-xs text-slate-500">In</dt><dd className="text-3xl font-extralight tracking-tight tabular-nums">{formatTime(record?.checkInTime)}</dd></div>
            <div><dt className="text-xs text-slate-500">Out</dt><dd className="text-3xl font-extralight tracking-tight tabular-nums">{record ? formatCheckOut(record.checkOutTime, record.attendanceDate) : '—'}</dd></div>
            <div><dt className="text-xs text-slate-500">Worked</dt><dd className="text-3xl font-extralight tracking-tight tabular-nums">{formatHours(record?.workingHours)}</dd></div>
          </dl>
          <div className="mt-6">
            {!checkedOut && (
              <div className="grid grid-cols-2 gap-3 sm:max-w-md">
                <Button onClick={() => punch('in')} loading={busy && !camera && !checkedIn} disabled={checkedIn} variant={checkedIn ? 'secondary' : 'primary'} className="h-12">
                  <LogIn className="h-4 w-4" /> {SelfServiceMessages.PunchIn}
                </Button>
                <Button onClick={() => punch('out')} loading={busy && !camera && checkedIn} disabled={!checkedIn} variant={checkedIn ? 'primary' : 'secondary'} className="h-12">
                  <LogOut className="h-4 w-4" /> {SelfServiceMessages.PunchOut}
                </Button>
              </div>
            )}
            {checkedOut && (
              <p className="text-sm text-slate-600 dark:text-slate-400">
                Done for the day. Left later than this?{' '}
                <button type="button" className="font-medium text-brand-700 underline dark:text-brand-300" disabled={busy} onClick={() => punch('out')}>Check out again</button>
              </p>
            )}
          </div>
          {note && <p className="mt-3 flex items-start gap-1.5 text-xs text-slate-500"><MapPin className="mt-px h-3.5 w-3.5 shrink-0" aria-hidden />{note}</p>}
        </>
      )}
      <PunchDialog action={camera} options={options} busy={busy} onCancel={() => setCamera(null)}
        onPunch={(selfie, position) => { if (camera) void send(camera, selfie, position); }} />
    </Card>
  );
}
