'use client';

import { QrCode, WifiOff } from 'lucide-react';
import QRCode from 'qrcode';
import { useEffect, useRef, useState } from 'react';
import { QrMessages as Msg } from '@/features/qr-points/messages';
import { keyFromHash, scanUrl, secondsLeft } from '@/features/qr-points/qr';
import { fetchDisplayCode, QrDisplayRefused } from '@/features/qr-points/services/qr-points.service';
import type { QrDisplayCode } from '@/features/qr-points/types';

const STORE = 'wk_qr_display_key';

type State = { kind: 'loading' } | { kind: 'nolink' } | { kind: 'refused' } | { kind: 'code'; code: QrDisplayCode; image: string; offline: boolean; nextAt: number };

/**
 * The gate screen (FR-17.6): shows the point's current QR code, fetched with its display key and renewed before it expires.
 * The key comes from the link's fragment once, is kept on this device, and is then removed from the address bar.
 */
export default function QrDisplayPage() {
  const [state, setState] = useState<State>({ kind: 'loading' });
  const [now, setNow] = useState(() => Date.now());
  const timer = useRef<number | undefined>(undefined);

  useEffect(() => {
    const fromHash = keyFromHash(window.location.hash);
    if (fromHash) {
      localStorage.setItem(STORE, fromHash);
      history.replaceState(null, '', window.location.pathname);
    }
    const key = fromHash ?? localStorage.getItem(STORE);
    if (!key) { setState({ kind: 'nolink' }); return; }

    let stopped = false;
    const abort = new AbortController();
    const load = async () => {
      try {
        const code = await fetchDisplayCode(key, abort.signal);
        const image = await QRCode.toDataURL(scanUrl(window.location.origin, code.code),
          { errorCorrectionLevel: 'M', margin: 1, width: 720, color: { dark: '#26262a', light: '#ffffff' } });
        if (stopped) return;
        // Fetch again a little before the code expires.
        const wait = Math.max(3, Math.min(code.refreshSeconds, secondsLeft(code.expiresAt, Date.now()) - 5));
        setState({ kind: 'code', code, image, offline: false, nextAt: Date.now() + wait * 1000 });
        timer.current = window.setTimeout(load, wait * 1000);
      } catch (e) {
        if (stopped) return;
        if (e instanceof QrDisplayRefused) { setState({ kind: 'refused' }); timer.current = window.setTimeout(load, 30_000); return; }
        setState((s) => (s.kind === 'code' ? { ...s, offline: true } : s));
        timer.current = window.setTimeout(load, 5_000);
      }
    };
    void load();

    // Keep the screen awake where the browser allows it.
    let lock: { release: () => Promise<void> } | null = null;
    const wake = async () => {
      try { lock = await (navigator as Navigator & { wakeLock?: { request: (t: 'screen') => Promise<{ release: () => Promise<void> }> } }).wakeLock?.request('screen') ?? null; } catch { /* not allowed */ }
    };
    void wake();
    const onVisible = () => { if (document.visibilityState === 'visible') void wake(); };
    document.addEventListener('visibilitychange', onVisible);
    const tick = window.setInterval(() => setNow(Date.now()), 1000);
    return () => {
      stopped = true;
      abort.abort();
      window.clearTimeout(timer.current);
      window.clearInterval(tick);
      document.removeEventListener('visibilitychange', onVisible);
      void lock?.release();
    };
  }, []);

  if (state.kind === 'nolink' || state.kind === 'refused') {
    return (
      <Frame>
        <div className="glass-thick mx-auto max-w-md rounded-[2rem] p-10 text-center">
          <QrCode className="mx-auto mb-4 h-10 w-10 text-slate-400" />
          <h1 className="text-2xl font-light text-slate-900 dark:text-slate-50">{state.kind === 'nolink' ? Msg.DisplayNoLink : Msg.DisplayRefused}</h1>
          <p className="mt-2 text-slate-500">{state.kind === 'nolink' ? Msg.DisplayNoLinkHint : Msg.DisplayRefusedHint}</p>
        </div>
      </Frame>
    );
  }

  const left = state.kind === 'code' ? secondsLeft(state.code.expiresAt, now) : 0;
  const stale = state.kind === 'code' && left === 0;
  const clock = new Date(now).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  return (
    <Frame>
      <div className="glass-thick mx-auto flex w-full max-w-3xl flex-col items-center rounded-[2.5rem] px-6 py-10 text-center sm:px-12">
        {state.kind === 'code' ? (
          <>
            <p className="text-sm text-slate-500">{[state.code.companyName, state.code.branchName].filter(Boolean).join(' · ')}</p>
            <h1 className="mt-1 text-4xl font-light tracking-tight text-slate-900 dark:text-slate-50">{state.code.pointName}</h1>
            <div className="relative mt-8 rounded-[2rem] bg-white p-5 shadow-[0_20px_60px_-20px_rgba(30,30,45,0.35)]">
              {/* eslint-disable-next-line @next/next/no-img-element -- a generated data URL */}
              <img src={state.image} alt={Msg.ScanToCheckIn} className={`h-[min(62vh,62vw)] w-[min(62vh,62vw)] max-h-[520px] max-w-[520px] transition-opacity ${stale ? 'opacity-20' : ''}`} />
              {stale && <span className="absolute inset-0 flex items-center justify-center gap-2 text-lg text-slate-700"><WifiOff className="h-5 w-5" />{Msg.Reconnecting}</span>}
            </div>
            <p className="mt-8 text-2xl font-light text-slate-900 dark:text-slate-100">{Msg.ScanToCheckIn}</p>
            <p className="mt-1 text-slate-500">{Msg.ScanHint}</p>
            <div className="mt-6 flex items-center gap-4 text-sm tabular-nums text-slate-500">
              <span className="text-3xl font-extralight text-slate-900 dark:text-slate-100">{clock}</span>
              <span aria-live="off">{state.offline && !stale ? Msg.Reconnecting : Msg.NewCodeIn(Math.max(0, Math.ceil((state.nextAt - now) / 1000)))}</span>
            </div>
          </>
        ) : (
          <div className="h-[min(62vh,62vw)] w-[min(62vh,62vw)] max-h-[520px] max-w-[520px] animate-pulse rounded-[2rem] bg-slate-900/[0.06]" />
        )}
      </div>
    </Frame>
  );
}

function Frame({ children }: { children: React.ReactNode }) {
  return <main className="flex min-h-screen items-center justify-center p-4 sm:p-8">{children}</main>;
}
