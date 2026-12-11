import { cn } from '@workora/shared/lib/utils';
import type { Shift } from '../types';

/** Fixed fills for the first shifts (by their order in the company's list); later shifts share a neutral fill. Codes are always printed. */
const TONES = [
  'bg-brand-300 text-slate-900',
  'bg-sky-200 text-slate-900',
  'bg-violet-200 text-slate-900',
  'bg-emerald-200 text-slate-900',
  'bg-rose-200 text-slate-900',
  'bg-orange-200 text-slate-900',
];
const OTHER = 'bg-slate-200 text-slate-900 dark:bg-slate-600 dark:text-slate-50';
export const OFF_TONE = 'bg-hatch text-slate-500 ring-1 ring-inset ring-slate-900/10 dark:text-slate-400 dark:ring-white/10';

/** Colour classes for a shift, stable per company: the shift's position among the company's shifts sorted by code. */
export function shiftTone(shiftId: number | null, shifts: Pick<Shift, 'id' | 'code'>[] | undefined): string {
  if (shiftId === null) return OFF_TONE;
  const order = [...(shifts ?? [])].sort((a, b) => a.code.localeCompare(b.code)).findIndex((s) => s.id === shiftId);
  return order >= 0 && order < TONES.length ? TONES[order]! : OTHER;
}

/** One chip per cycle day: the shift code, or "Off". */
export function CycleStrip({ days, shifts, codeOf, highlight, size = 'md' }: {
  days: (number | null)[];
  shifts: Pick<Shift, 'id' | 'code'>[] | undefined;
  codeOf: (shiftId: number) => string;
  /** 0-based day to ring, e.g. the start day. */
  highlight?: number;
  size?: 'sm' | 'md';
}) {
  return (
    <ol className="flex flex-wrap gap-1" aria-label="Cycle days">
      {days.map((d, i) => (
        <li key={i} title={`Day ${i + 1}: ${d === null ? 'Off' : codeOf(d)}`}
          className={cn('flex items-center justify-center rounded-full font-medium tabular-nums',
            size === 'sm' ? 'h-6 min-w-6 px-1.5 text-[10px]' : 'h-8 min-w-8 px-2 text-xs',
            shiftTone(d, shifts), highlight === i && 'ring-2 ring-brand-600 ring-offset-1 ring-offset-transparent')}>
          {d === null ? 'Off' : codeOf(d)}
        </li>
      ))}
    </ol>
  );
}
