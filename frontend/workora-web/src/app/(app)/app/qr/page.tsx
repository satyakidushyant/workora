'use client';

import { CheckCircle2, CircleSlash, LogIn, LogOut, ScanLine, XCircle } from 'lucide-react';
import Link from 'next/link';
import { useSearchParams } from 'next/navigation';
import { Suspense, useCallback, useEffect, useRef, useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { Spinner } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatTime } from '@/features/attendance/format';
import { coord, currentPosition } from '@/features/field/geo';
import { SelfieCamera } from '@/features/my/components/selfie-camera';
import { useCheckInOptions, useRefreshMine } from '@/features/my/hooks/useMy';
import type { PunchCaptureInput } from '@/features/my/services/my.service';
import { QrMessages as Msg } from '@/features/qr-points/messages';
import { qrPointsService } from '@/features/qr-points/services/qr-points.service';
import type { QrPunchResult } from '@/features/qr-points/types';

type State = { kind: 'working' } | { kind: 'camera' } | { kind: 'done'; result: QrPunchResult } | { kind: 'failed'; message: string };

/** Opened by scanning a gate's QR code (FR-17.6): checks the signed-in employee in, or out. */
function Scan() {
  const code = useSearchParams().get('c');
  const { data: options, isLoading } = useCheckInOptions(!!code);
  const refresh = useRefreshMine();
  const [state, setState] = useState<State>({ kind: 'working' });
  const [busy, setBusy] = useState(false);
  const started = useRef(false);

  const send = useCallback(async (selfie: Blob | null) => {
    if (!code) return;
    setBusy(true);
    try {
      const capture: PunchCaptureInput = { selfie };
      if (options?.location) {
        const p = await currentPosition();
        capture.latitude = coord(p.latitude);
        capture.longitude = coord(p.longitude);
        capture.accuracy = p.accuracy == null ? null : Math.round(p.accuracy);
      }
      const result = await qrPointsService.punch(code, capture);
      setState({ kind: 'done', result });
      await refresh();
    } catch (e) {
      setState({ kind: 'failed', message: ApiError.from(e).message || Msg.ScanAgain });
    } finally {
      setBusy(false);
    }
  }, [code, options, refresh]);

  // Punch once, as soon as the company's rules are known; with a selfie the camera opens first.
  useEffect(() => {
    if (!code || isLoading || started.current) return;
    started.current = true;
    if (options?.selfie) setState({ kind: 'camera' });
    else void send(null);
  }, [code, isLoading, options, send]);

  if (!code) return <Result icon={<ScanLine className="h-10 w-10 text-slate-400" />} title={Msg.NoCode} body={Msg.NoCodeHint} />;

  if (state.kind === 'done') {
    const { action, record, pointName } = state.result;
    const time = action === 'checkOut' ? record.checkOutTime : record.checkInTime;
    return (
      <Result
        icon={action === 'none' ? <CircleSlash className="h-10 w-10 text-slate-400" /> : <CheckCircle2 className="h-10 w-10 text-emerald-500" />}
        title={action === 'checkIn' ? Msg.CheckedIn : action === 'checkOut' ? Msg.CheckedOut : Msg.Already}
        big={formatTime(time)}
        body={Msg.At(formatTime(time), pointName)}
        badge={action === 'checkIn' ? <LogIn className="h-4 w-4" /> : action === 'checkOut' ? <LogOut className="h-4 w-4" /> : null} />
    );
  }

  if (state.kind === 'failed') {
    return <Result icon={<XCircle className="h-10 w-10 text-red-500" />} title={Msg.Failed} body={state.message} />;
  }

  return (
    <>
      <Result icon={<Spinner className="h-10 w-10" />} title={Msg.Working} />
      <SelfieCamera open={state.kind === 'camera'} title={Msg.SelfieTitle} busy={busy}
        onCancel={() => setState({ kind: 'failed', message: Msg.ScanAgain })} onTaken={(photo) => void send(photo)} />
    </>
  );
}

function Result({ icon, title, big, body, badge }: { icon: React.ReactNode; title: string; big?: string; body?: string; badge?: React.ReactNode }) {
  return (
    <Card className="mx-auto mt-6 max-w-md p-8 text-center">
      <div className="mb-4 flex justify-center">{icon}</div>
      <h1 className="flex items-center justify-center gap-2 text-2xl font-light tracking-tight text-slate-900 dark:text-slate-50">{badge}{title}</h1>
      {big && <p className="mt-3 text-6xl font-extralight tabular-nums text-slate-900 dark:text-slate-50">{big}</p>}
      {body && <p className="mt-3 text-sm text-slate-500">{body}</p>}
      <Button variant="secondary" className="mt-6" asChild><Link href="/app/dashboard">{Msg.ToToday}</Link></Button>
    </Card>
  );
}

export default function QrScanPage() {
  return (
    <RequireModule module={ModuleCodes.Attendance}>
      <RequirePermission permission={Permissions.AttendanceSelf}>
        <Suspense fallback={null}><Scan /></Suspense>
      </RequirePermission>
    </RequireModule>
  );
}
