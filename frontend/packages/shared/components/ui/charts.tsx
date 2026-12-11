'use client';

import { useState } from 'react';
import { cn, formatNumber } from '../../lib/utils';

/**
 * Categorical colours in fixed order (validated for colour-blind separation on the cream and dark surfaces).
 * On the light surface slots 2-5 sit under 3:1 contrast, so every multi-colour chart shows a legend with values.
 * Colour follows the item, never its rank: give items a stable order.
 */
export const SERIES_STROKE = [
  'stroke-[#257de0] dark:stroke-[#338ced]',
  'stroke-[#f47230] dark:stroke-[#e76624]',
  'stroke-[#00b894] dark:stroke-[#00a888]',
  'stroke-[#f2a600] dark:stroke-[#d28e05]',
  'stroke-[#ee7fac] dark:stroke-[#e24d8b]',
] as const;

/** The same colours as backgrounds, for legend dots. */
export const SERIES_DOT = [
  'bg-[#257de0] dark:bg-[#338ced]',
  'bg-[#f47230] dark:bg-[#e76624]',
  'bg-[#00b894] dark:bg-[#00a888]',
  'bg-[#f2a600] dark:bg-[#d28e05]',
  'bg-[#ee7fac] dark:bg-[#e24d8b]',
] as const;

export interface Datum { label: string; value: number }

function HiddenTable({ caption, data, unit }: { caption: string; data: Datum[]; unit?: string }) {
  return (
    <table className="sr-only">
      <caption>{caption}</caption>
      <thead><tr><th scope="col">Item</th><th scope="col">Value</th></tr></thead>
      <tbody>{data.map((d) => <tr key={d.label}><td>{d.label}</td><td>{formatNumber(d.value)}{unit ? ` ${unit}` : ''}</td></tr>)}</tbody>
    </table>
  );
}

/** One series of bars (counts per day, per department). Hover a bar for its value; the highest is labelled. */
export function BarChart({ data, title, unit, height = 180 }: { data: Datum[]; title: string; unit?: string; height?: number }) {
  const [hover, setHover] = useState<number | null>(null);
  const max = Math.max(1, ...data.map((d) => d.value));
  const top = data.reduce((best, d, i) => (d.value > (data[best]?.value ?? -Infinity) ? i : best), 0);
  const grid = [0.5, 1];
  return (
    <figure className="relative">
      <figcaption className="sr-only">{title}</figcaption>
      <div className="relative" style={{ height }}>
        {grid.map((g) => (
          <div key={g} className="absolute inset-x-0 border-t border-dashed border-slate-900/[0.06] dark:border-white/[0.08]" style={{ bottom: `${g * 100}%` }}>
            <span className="absolute -top-2 right-0 bg-transparent text-[10px] tabular-nums text-slate-400">{formatNumber(Math.round(max * g))}</span>
          </div>
        ))}
        <div className="absolute inset-0 flex items-end gap-[2px] border-b border-slate-900/10 pr-8 dark:border-white/10" aria-hidden>
          {data.map((d, i) => (
            <div key={d.label} className="relative flex h-full flex-1 items-end justify-center" onMouseEnter={() => setHover(i)} onMouseLeave={() => setHover(null)}>
              <div className={cn('w-full max-w-10 rounded-t-[4px] bg-brand-600 transition-opacity', hover !== null && hover !== i && 'opacity-40')}
                style={{ height: `${(d.value / max) * 100}%`, minHeight: d.value > 0 ? 2 : 0 }} />
              {(i === top && hover === null) && <span className="absolute text-[11px] tabular-nums text-slate-700 dark:text-slate-300" style={{ bottom: `calc(${(d.value / max) * 100}% + 4px)` }}>{formatNumber(d.value)}</span>}
              {hover === i && (
                <span className="absolute z-10 whitespace-nowrap rounded-xl bg-ink px-2.5 py-1.5 text-xs text-white shadow-lg dark:bg-white dark:text-slate-900" style={{ bottom: `calc(${(d.value / max) * 100}% + 8px)` }}>
                  {d.label}: <b className="font-medium tabular-nums">{formatNumber(d.value)}</b>{unit ? ` ${unit}` : ''}
                </span>
              )}
            </div>
          ))}
        </div>
      </div>
      <div className="mt-1.5 flex gap-[2px] pr-8 text-[10px] text-slate-500" aria-hidden>
        {data.map((d, i) => <span key={d.label} className="flex-1 truncate text-center">{data.length > 14 && i % 2 ? '' : d.label}</span>)}
      </div>
      <HiddenTable caption={title} data={data} unit={unit} />
    </figure>
  );
}

/** A small trend line for a stat tile. Hover shows the point under the cursor. */
export function Sparkline({ data, title, width = 160, height = 44 }: { data: Datum[]; title: string; width?: number; height?: number }) {
  const [hover, setHover] = useState<number | null>(null);
  if (data.length < 2) return null;
  const vals = data.map((d) => d.value);
  const min = Math.min(...vals);
  const max = Math.max(...vals);
  const x = (i: number) => 4 + (i / (data.length - 1)) * (width - 8);
  const y = (v: number) => height - 4 - (max === min ? 0.5 : (v - min) / (max - min)) * (height - 8);
  const path = data.map((d, i) => `${i ? 'L' : 'M'}${x(i).toFixed(1)},${y(d.value).toFixed(1)}`).join(' ');
  const h = hover !== null ? data[hover] : undefined;
  const last = data[data.length - 1]!;
  return (
    <figure className="relative inline-block">
      <svg width={width} height={height} role="img" aria-label={`${title}: from ${formatNumber(data[0]!.value)} to ${formatNumber(last.value)}`}
        onMouseLeave={() => setHover(null)}
        onMouseMove={(e) => { const r = e.currentTarget.getBoundingClientRect(); setHover(Math.round(((e.clientX - r.left - 4) / (width - 8)) * (data.length - 1))); }}>
        <path d={path} fill="none" strokeWidth={2} strokeLinejoin="round" strokeLinecap="round" className="stroke-brand-600" />
        {h && hover !== null && <line x1={x(hover)} x2={x(hover)} y1={0} y2={height} className="stroke-slate-400/50" strokeDasharray="2 2" />}
        <circle cx={x(h && hover !== null ? hover : data.length - 1)} cy={y((h ?? last).value)} r={4} strokeWidth={2} className="fill-brand-600 stroke-white dark:stroke-slate-900" />
      </svg>
      {h && (
        <span className="pointer-events-none absolute -top-8 left-1/2 -translate-x-1/2 whitespace-nowrap rounded-xl bg-ink px-2 py-1 text-[11px] text-white shadow-lg dark:bg-white dark:text-slate-900">
          {h.label}: <b className="font-medium tabular-nums">{formatNumber(h.value)}</b>
        </span>
      )}
    </figure>
  );
}

/** Parts of a whole (headcount by type) with a legend that carries the values. Up to five parts; fold the rest into "Other". */
export function DonutChart({ data, title, size = 150, centerLabel }: { data: Datum[]; title: string; size?: number; centerLabel?: string }) {
  const [hover, setHover] = useState<number | null>(null);
  const parts = data.slice(0, SERIES_STROKE.length);
  const total = parts.reduce((s, d) => s + d.value, 0);
  const r = size / 2 - 10;
  const c = 2 * Math.PI * r;
  const gap = parts.filter((d) => d.value > 0).length > 1 ? 2 : 0;
  let offset = 0;
  const h = hover !== null ? parts[hover] : undefined;
  return (
    <figure className="flex flex-wrap items-center gap-6">
      <figcaption className="sr-only">{title}</figcaption>
      <div className="relative" style={{ width: size, height: size }}>
        <svg width={size} height={size} className="-rotate-90" aria-hidden>
          <circle cx={size / 2} cy={size / 2} r={r} fill="none" strokeWidth={14} className="stroke-slate-900/[0.05] dark:stroke-white/[0.06]" />
          {total > 0 && parts.map((d, i) => {
            const len = (d.value / total) * c;
            const seg = (
              <circle key={d.label} cx={size / 2} cy={size / 2} r={r} fill="none" strokeWidth={hover === i ? 18 : 14}
                strokeDasharray={`${Math.max(0, len - gap)} ${c}`} strokeDashoffset={-offset}
                className={cn('cursor-pointer transition-all', SERIES_STROKE[i],
                  hover !== null && hover !== i && 'opacity-40')}
                onMouseEnter={() => setHover(i)} onMouseLeave={() => setHover(null)} />
            );
            offset += len;
            return seg;
          })}
        </svg>
        <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center text-center">
          <span className="text-2xl font-light tabular-nums text-slate-900 dark:text-slate-100">{formatNumber(h ? h.value : total)}</span>
          <span className="max-w-[70%] truncate text-[11px] text-slate-500">{h ? h.label : centerLabel ?? 'Total'}</span>
        </div>
      </div>
      <ul className="space-y-1.5 text-sm">
        {parts.map((d, i) => (
          <li key={d.label} className={cn('flex items-center gap-2.5 transition-opacity', hover !== null && hover !== i && 'opacity-50')}
            onMouseEnter={() => setHover(i)} onMouseLeave={() => setHover(null)}>
            <span className={cn('h-2.5 w-2.5 rounded-full', SERIES_DOT[i])} />
            <span className="text-slate-700 dark:text-slate-300">{d.label}</span>
            <span className="ml-auto pl-4 tabular-nums text-slate-900 dark:text-slate-100">{formatNumber(d.value)}</span>
            <span className="w-10 text-right text-xs tabular-nums text-slate-500">{total ? Math.round((d.value / total) * 100) : 0}%</span>
          </li>
        ))}
      </ul>
      <HiddenTable caption={title} data={parts} />
    </figure>
  );
}
