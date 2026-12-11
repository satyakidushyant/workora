'use client';

import { Camera, CheckCircle2, ExternalLink, LoaderCircle, LogIn, LogOut, MapPin, TriangleAlert } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Modal } from '@workora/shared/components/ui/modal';
import { cn } from '@workora/shared/lib/utils';
import { metres, rangeCheck, type CheckInOptions } from '@/features/attendance/punch';
import { currentPosition } from '@/features/field/geo';
import type { Position } from '@/features/field/types';
import { SelfServiceMessages as Msg } from '@/features/my/messages';
import { myService } from '@/features/my/services/my.service';

const MAX_SIDE = 960;

function frame(v: HTMLVideoElement): Promise<Blob | null> {
  const scale = Math.min(1, MAX_SIDE / Math.max(v.videoWidth, v.videoHeight));
  const c = document.createElement('canvas');
  c.width = Math.round(v.videoWidth * scale);
  c.height = Math.round(v.videoHeight * scale);
  c.getContext('2d')?.drawImage(v, 0, 0, c.width, c.height);
  return new Promise((resolve) => c.toBlob(resolve, 'image/jpeg', 0.85));
}

type Loc = { state: 'idle' | 'finding' } | { state: 'found'; p: Position } | { state: 'failed'; message: string };

/**
 * One screen for a check-in or check-out (FR-17.1): the live camera when a selfie is asked for, where you are and how far that is from
 * your office, then one button that takes the photo and punches. The server still decides; this only shows what it will say.
 */
export function PunchDialog({ action, options, busy, onCancel, onPunch }: {
  action: 'in' | 'out' | null; options: CheckInOptions | undefined; busy: boolean;
  onCancel: () => void; onPunch: (selfie: Blob | null, position: Position | null) => void;
}) {
  const open = action !== null;
  const wantsSelfie = !!options?.selfie;
  const wantsLocation = !!options?.location;
  const video = useRef<HTMLVideoElement>(null);
  const stream = useRef<MediaStream | null>(null);
  const [live, setLive] = useState(false);
  const [cameraProblem, setCameraProblem] = useState<string | null>(null);
  const [loc, setLoc] = useState<Loc>({ state: 'idle' });
  const [address, setAddress] = useState<string | null>(null);

  const stop = useCallback(() => { stream.current?.getTracks().forEach((t) => t.stop()); stream.current = null; setLive(false); }, []);
  const startCamera = useCallback(async () => {
    setCameraProblem(null);
    if (!navigator.mediaDevices?.getUserMedia) { setCameraProblem(Msg.CameraUnsupported); return; }
    try {
      const s = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'user', width: { ideal: 1280 } }, audio: false });
      stream.current = s;
      if (video.current) { video.current.srcObject = s; await video.current.play().catch(() => undefined); }
      setLive(true);
    } catch (e) {
      setCameraProblem(e instanceof DOMException && e.name === 'NotAllowedError' ? Msg.CameraDenied : Msg.CameraUnavailable);
    }
  }, []);
  const locate = useCallback(async () => {
    setLoc({ state: 'finding' });
    setAddress(null);
    let p: Position;
    try { p = await currentPosition(); setLoc({ state: 'found', p }); }
    catch (e) { setLoc({ state: 'failed', message: e instanceof Error ? e.message : Msg.LocationFailed }); return; }
    // The street address is only a help; without it the coordinates show.
    try { setAddress(await myService.place(p.latitude, p.longitude)); } catch { setAddress(null); }
  }, []);

  useEffect(() => {
    if (!open) return;
    if (wantsSelfie) void startCamera();
    if (wantsLocation) void locate(); else setLoc({ state: 'idle' });
    return () => stop();
  }, [open, wantsSelfie, wantsLocation, startCamera, locate, stop]);

  const range = loc.state === 'found' && options ? rangeCheck(options, loc.p) : null;
  const ready = (!wantsSelfie || live) && (!wantsLocation || (loc.state === 'found' && range?.kind !== 'rough'));

  const punch = async () => {
    const selfie = wantsSelfie && video.current ? await frame(video.current) : null;
    if (wantsSelfie && !selfie) { setCameraProblem(Msg.PhotoNotTaken); return; }
    onPunch(selfie, loc.state === 'found' ? loc.p : null);
  };

  const title = action === 'out' ? Msg.PunchOutTitle : Msg.PunchInTitle;
  const Icon = action === 'out' ? LogOut : LogIn;

  return (
    <Modal open={open} onOpenChange={(v) => { if (!v && !busy) onCancel(); }} title={title} description={Msg.PunchDialogHint}
      footer={<>
        <Button variant="secondary" onClick={onCancel} disabled={busy}>{Msg.Cancel}</Button>
        <Button onClick={() => void punch()} loading={busy} disabled={!ready}>
          {wantsSelfie ? <Camera className="h-4 w-4" /> : <Icon className="h-4 w-4" />} {wantsSelfie ? Msg.CaptureAndPunch(action === 'out') : action === 'out' ? Msg.PunchOut : Msg.PunchIn}
        </Button>
      </>}>
      <div className="space-y-3">
        {wantsSelfie && (
          <div className="relative aspect-video w-full overflow-hidden rounded-2xl bg-slate-900">
            <video ref={video} playsInline muted className={live ? 'h-full w-full -scale-x-100 object-cover' : 'hidden'} aria-label={Msg.CameraPreview} />
            {!live && (
              <div className="absolute inset-0 flex flex-col items-center justify-center gap-2 p-4 text-center text-sm text-slate-300">
                {cameraProblem ? <><TriangleAlert className="h-6 w-6 text-amber-400" />{cameraProblem}<button type="button" className="underline" onClick={() => void startCamera()}>{Msg.TryAgain}</button></>
                  : <><LoaderCircle className="h-6 w-6 animate-spin" />{Msg.StartingCamera}</>}
              </div>
            )}
          </div>
        )}
        {wantsLocation && (
          <div className="glass-thin rounded-2xl p-3.5">
            <div className="flex items-start gap-2.5">
              <MapPin className="mt-0.5 h-4 w-4 shrink-0 text-slate-500" aria-hidden />
              <div className="min-w-0 flex-1 text-sm">
                <p className="font-medium text-slate-900 dark:text-slate-100">{Msg.YourLocation}</p>
                {loc.state === 'finding' && <p className="text-slate-500">{Msg.FindingLocation}</p>}
                {loc.state === 'failed' && <p className="text-red-600">{loc.message} <button type="button" className="underline" onClick={() => void locate()}>{Msg.TryAgain}</button></p>}
                {loc.state === 'found' && address && <p className="line-clamp-2 text-slate-700 dark:text-slate-300" title={address}>{address}</p>}
                {loc.state === 'found' && (
                  <p className={cn('flex flex-wrap items-center gap-x-2', address ? 'text-xs text-slate-500' : 'text-slate-600 dark:text-slate-400')}>
                    <span className="tabular-nums">{loc.p.latitude.toFixed(5)}, {loc.p.longitude.toFixed(5)}</span>
                    {loc.p.accuracy != null && <span>· ±{Math.round(loc.p.accuracy)} m</span>}
                    <a className="inline-flex items-center gap-1 text-slate-700 underline dark:text-slate-300" target="_blank" rel="noopener noreferrer"
                      href={`https://www.openstreetmap.org/?mlat=${loc.p.latitude}&mlon=${loc.p.longitude}#map=18/${loc.p.latitude}/${loc.p.longitude}`}>
                      {Msg.ViewOnMap} <ExternalLink className="h-3 w-3" aria-hidden />
                    </a>
                  </p>
                )}
              </div>
              {loc.state === 'found' && <button type="button" className="text-xs text-slate-500 underline" onClick={() => void locate()}>{Msg.Refresh}</button>}
            </div>
          </div>
        )}
        {range && (
          <div role="status" className={cn('flex items-center gap-2 rounded-2xl px-3.5 py-2.5 text-sm font-medium',
            range.kind === 'inside' ? 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-300'
              : range.kind === 'noPlace' ? 'bg-slate-900/5 text-slate-600 dark:bg-white/5 dark:text-slate-300'
                : 'bg-red-500/10 text-red-700 dark:text-red-300')}>
            {range.kind === 'inside' ? <CheckCircle2 className="h-4 w-4 shrink-0" /> : <TriangleAlert className="h-4 w-4 shrink-0" />}
            {range.kind === 'inside' ? Msg.WithinRange(range.distance == null ? null : metres(range.distance), options?.branchName ?? null)
              : range.kind === 'outside' ? Msg.OutOfRange(metres(range.distance!), options?.branchName ?? '', options?.radiusMeters ?? 0)
                : range.kind === 'rough' ? Msg.LocationTooRough
                  : Msg.NoOfficePlace}
          </div>
        )}
      </div>
    </Modal>
  );
}
