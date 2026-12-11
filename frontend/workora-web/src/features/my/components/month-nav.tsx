'use client';

import { ChevronLeft, ChevronRight } from 'lucide-react';
import { addMonths, monthTitle } from '@/features/my/calendar';
import { currentMonth } from '@/lib/dates';

/** Previous / month / next, plus "This month"; months after `max` are off. */
export function MonthNav({ value, onChange, max }: { value: string; onChange: (v: string) => void; max?: string }) {
  const next = addMonths(value, 1);
  const btn = 'flex h-9 w-9 items-center justify-center rounded-full text-slate-600 hover:bg-white disabled:opacity-30 disabled:hover:bg-transparent dark:text-slate-300 dark:hover:bg-white/10';
  return (
    <div className="flex items-center gap-2">
      <div className="flex items-center gap-1 glass-thin rounded-full p-1">
        <button type="button" className={btn} aria-label="Previous month" onClick={() => onChange(addMonths(value, -1))}><ChevronLeft className="h-4 w-4" /></button>
        <span className="min-w-36 text-center text-sm font-medium tabular-nums text-slate-900 dark:text-slate-100" aria-live="polite">{monthTitle(value)}</span>
        <button type="button" className={btn} aria-label="Next month" disabled={!!max && next > max} onClick={() => onChange(next)}><ChevronRight className="h-4 w-4" /></button>
      </div>
      <button type="button" disabled={value === currentMonth()} onClick={() => onChange(currentMonth())}
        className="rounded-full px-3.5 py-2 text-sm text-slate-700 glass-thin hover:bg-white disabled:opacity-40 dark:text-slate-200 dark:hover:bg-white/10">This month</button>
    </div>
  );
}
