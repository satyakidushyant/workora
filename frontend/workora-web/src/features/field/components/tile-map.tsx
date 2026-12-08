'use client';

import { Crosshair, Minus, Plus } from 'lucide-react';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { cn } from '@workora/shared/lib/utils';
import { fitView, panBy, TileAttribution, tilesFor, TileUrl, tileUrl, toScreen, zoomBy, type LatLon, type MapView } from '../map';
import { FieldMessages as Msg } from '../messages';

export interface MapMarker extends LatLon {
  key: string;
  label: string;
  /** Drawn inside the marker, such as initials. */
  text?: string;
  tone: 'online' | 'offline' | 'checkin' | 'checkout' | 'last';
  onClick?: () => void;
}

const markerClass: Record<MapMarker['tone'], string> = {
  online: 'h-7 w-7 bg-emerald-600 text-white',
  offline: 'h-7 w-7 bg-slate-500 text-white',
  checkin: 'h-3.5 w-3.5 bg-emerald-600',
  checkout: 'h-3.5 w-3.5 border-2 border-emerald-600 bg-white',
  last: 'h-3 w-3 bg-brand-600',
};

/**
 * A map drawn from map tiles (FR-27.4), with markers and an optional route line. It starts fitted to what it shows; it can be
 * dragged, zoomed with the buttons and fitted again.
 */
export function TileMap({ markers, route, height = 420, label, children }: {
  markers: MapMarker[]; route?: LatLon[]; height?: number; label: string; children?: ReactNode;
}) {
  const box = useRef<HTMLDivElement>(null);
  const [width, setWidth] = useState(640);
  const everything = [...markers, ...(route ?? [])];
  const fitKey = everything.map((p) => `${p.latitude},${p.longitude}`).join(';');
  const [view, setView] = useState<MapView>(() => fitView(everything, width, height));
  const drag = useRef<{ x: number; y: number } | null>(null);

  useEffect(() => {
    const el = box.current;
    if (!el) return;
    const ro = new ResizeObserver(([e]) => e && setWidth(Math.max(200, Math.round(e.contentRect.width))));
    ro.observe(el);
    return () => ro.disconnect();
  }, []);
  // Fit again when what is shown or the size changes.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  useEffect(() => setView(fitView(everything, width, height)), [fitKey, width, height]);

  const at = (p: LatLon) => toScreen(p, view, width, height);
  const line = route && route.length > 1 ? route.map((p) => { const s = at(p); return `${s.x},${s.y}`; }).join(' ') : null;

  return (
    <div ref={box} role="region" aria-label={label} className="relative w-full touch-none select-none overflow-hidden rounded-md bg-slate-100 dark:bg-slate-800"
      style={{ height }}
      onPointerDown={(e) => { if ((e.target as HTMLElement).closest('button')) return; drag.current = { x: e.clientX, y: e.clientY }; e.currentTarget.setPointerCapture(e.pointerId); }}
      onPointerMove={(e) => {
        if (!drag.current) return;
        const dx = e.clientX - drag.current.x;
        const dy = e.clientY - drag.current.y;
        drag.current = { x: e.clientX, y: e.clientY };
        setView((v) => panBy(v, dx, dy));
      }}
      onPointerUp={() => { drag.current = null; }}
      onPointerCancel={() => { drag.current = null; }}>
      {tilesFor(view, width, height).map((t) => (
        // eslint-disable-next-line @next/next/no-img-element
        <img key={t.key} src={tileUrl(TileUrl, t)} alt="" draggable={false} width={256} height={256} loading="lazy"
          className="pointer-events-none absolute max-w-none" style={{ left: t.left, top: t.top }} />
      ))}
      {line && (
        <svg className="pointer-events-none absolute inset-0" width={width} height={height} aria-hidden>
          <polyline points={line} fill="none" strokeWidth={3} strokeLinejoin="round" strokeLinecap="round" className="stroke-brand-600" />
        </svg>
      )}
      {markers.map((m) => {
        const s = at(m);
        if (s.x < -20 || s.y < -20 || s.x > width + 20 || s.y > height + 20) return null;
        const cls = cn('absolute flex -translate-x-1/2 -translate-y-1/2 items-center justify-center rounded-full text-[10px] font-semibold shadow ring-2 ring-white dark:ring-slate-900',
          markerClass[m.tone], m.onClick && 'cursor-pointer hover:scale-110 focus:outline-none focus-visible:ring-brand-500');
        return m.onClick
          ? <button key={m.key} type="button" title={m.label} aria-label={m.label} onClick={m.onClick} className={cls} style={{ left: s.x, top: s.y }}>{m.text}</button>
          : <span key={m.key} title={m.label} role="img" aria-label={m.label} className={cls} style={{ left: s.x, top: s.y }}>{m.text}</span>;
      })}
      <div className="absolute right-2 top-2 flex flex-col overflow-hidden rounded-md border border-slate-200 bg-white shadow-sm dark:border-slate-700 dark:bg-slate-900">
        {[
          { label: Msg.ZoomIn, icon: Plus, run: () => setView((v) => zoomBy(v, 1)) },
          { label: Msg.ZoomOut, icon: Minus, run: () => setView((v) => zoomBy(v, -1)) },
          { label: Msg.FitMap, icon: Crosshair, run: () => setView(fitView(everything, width, height)) },
        ].map(({ label: l, icon: Icon, run }) => (
          <button key={l} type="button" aria-label={l} title={l} onClick={run}
            className="flex h-8 w-8 items-center justify-center text-slate-700 hover:bg-slate-100 dark:text-slate-200 dark:hover:bg-slate-800">
            <Icon className="h-4 w-4" aria-hidden />
          </button>
        ))}
      </div>
      {children}
      <p className="absolute bottom-0 right-0 bg-white/80 px-1.5 text-[10px] text-slate-600 dark:bg-slate-900/80 dark:text-slate-300">{TileAttribution}</p>
    </div>
  );
}
