'use client';

import { Check, ChevronDown, Eye, EyeOff, Minus, Plus, Search, X } from 'lucide-react';
import {
  forwardRef, useId, useMemo, useRef, useState,
  type ClipboardEvent, type InputHTMLAttributes, type KeyboardEvent, type ReactNode,
} from 'react';
import { cn } from '../../lib/utils';
import { Input } from './input';

/** On/off switch. A real checkbox underneath, so forms and screen readers treat it as one. */
export const Switch = forwardRef<HTMLInputElement, Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> & { label?: ReactNode; hint?: ReactNode }>(
  ({ label, hint, className, id, ...props }, ref) => {
    const auto = useId();
    const inputId = id ?? auto;
    return (
      <label htmlFor={inputId} className={cn('inline-flex cursor-pointer items-start gap-3 text-sm has-[:disabled]:cursor-not-allowed has-[:disabled]:opacity-60', className)}>
        <span className="relative mt-0.5 inline-flex h-6 w-11 shrink-0">
          <input ref={ref} id={inputId} type="checkbox" role="switch" className="peer sr-only" {...props} />
          <span className="absolute inset-0 rounded-full border border-white/70 bg-slate-900/10 shadow-[inset_0_1px_2px_rgba(30,30,45,0.12)] transition-colors peer-checked:bg-brand-600 peer-focus-visible:ring-2 peer-focus-visible:ring-brand-400/50 dark:border-white/10 dark:bg-white/10" />
          <span className="absolute left-0.5 top-0.5 h-5 w-5 rounded-full bg-white shadow-md transition-transform peer-checked:translate-x-5" />
        </span>
        {(label || hint) && (
          <span>
            {label && <span className="text-slate-800 dark:text-slate-200">{label}</span>}
            {hint && <span className="block text-xs text-slate-500">{hint}</span>}
          </span>
        )}
      </label>
    );
  },
);
Switch.displayName = 'Switch';

export interface ChoiceOption<V extends string> { value: V; label: ReactNode; hint?: ReactNode; disabled?: boolean }

/** A list of radio buttons drawn as glass circles. */
export function RadioGroup<V extends string>({ name, value, onChange, options, label, inline, className }: {
  name: string; value: V | null; onChange: (value: V) => void; options: ChoiceOption<V>[]; label?: string; inline?: boolean; className?: string;
}) {
  return (
    <fieldset className={className}>
      {label && <legend className="mb-1.5 text-sm font-medium text-slate-700 dark:text-slate-300">{label}</legend>}
      <div className={cn('flex gap-x-5 gap-y-2', inline ? 'flex-wrap' : 'flex-col')}>
        {options.map((o) => (
          <label key={o.value} className="flex cursor-pointer items-start gap-2.5 text-sm has-[:disabled]:cursor-not-allowed has-[:disabled]:opacity-60">
            <input type="radio" name={name} value={o.value} checked={value === o.value} disabled={o.disabled}
              onChange={() => onChange(o.value)} className="peer sr-only" />
            <span className="mt-0.5 flex h-[18px] w-[18px] shrink-0 items-center justify-center rounded-full border border-slate-300 bg-white/70 shadow-[inset_0_1px_2px_rgba(30,30,45,0.08)] transition-colors peer-checked:border-brand-600 peer-checked:[&>span]:scale-100 peer-focus-visible:ring-2 peer-focus-visible:ring-brand-400/50 dark:border-white/20 dark:bg-white/5">
              <span className="h-2 w-2 scale-0 rounded-full bg-brand-600 transition-transform" />
            </span>
            <span>
              <span className="text-slate-800 dark:text-slate-200">{o.label}</span>
              {o.hint && <span className="block text-xs text-slate-500">{o.hint}</span>}
            </span>
          </label>
        ))}
      </div>
    </fieldset>
  );
}

/** A pill row of mutually exclusive choices, for switching views or filters in place. */
export function SegmentedControl<V extends string>({ value, onChange, options, label, size = 'md', className }: {
  value: V; onChange: (value: V) => void; options: ChoiceOption<V>[]; label: string; size?: 'sm' | 'md'; className?: string;
}) {
  return (
    <div role="radiogroup" aria-label={label} className={cn('inline-flex max-w-full flex-wrap gap-1 glass-thin rounded-full p-1', className)}>
      {options.map((o) => {
        const on = o.value === value;
        return (
          <button key={o.value} type="button" role="radio" aria-checked={on} disabled={o.disabled} onClick={() => onChange(o.value)}
            className={cn('rounded-full transition-colors disabled:opacity-50', size === 'sm' ? 'px-3 py-1 text-xs' : 'px-4 py-1.5 text-sm',
              on ? 'bg-brand-600 text-white on-brand shadow-sm' : 'text-slate-600 hover:bg-white hover:text-slate-900 dark:text-slate-300 dark:hover:bg-white/10')}>
            {o.label}
          </button>
        );
      })}
    </div>
  );
}

/** Password field with a show/hide button. */
export const PasswordInput = forwardRef<HTMLInputElement, Omit<InputHTMLAttributes<HTMLInputElement>, 'type'>>(({ className, ...props }, ref) => {
  const [shown, setShown] = useState(false);
  return (
    <div className="relative">
      <Input ref={ref} type={shown ? 'text' : 'password'} className={cn('pr-10', className)} {...props} />
      <button type="button" onClick={() => setShown((s) => !s)} aria-label={shown ? 'Hide password' : 'Show password'}
        className="absolute right-1.5 top-1/2 -translate-y-1/2 rounded-full p-1.5 text-slate-400 hover:bg-slate-900/5 hover:text-slate-700 dark:hover:bg-white/10">
        {shown ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
      </button>
    </div>
  );
});
PasswordInput.displayName = 'PasswordInput';

/** Rounded search box with a clear button. */
export function SearchInput({ value, onChange, placeholder = 'Search', label = 'Search', className }: {
  value: string; onChange: (value: string) => void; placeholder?: string; label?: string; className?: string;
}) {
  return (
    <div className={cn('relative', className)}>
      <Search className="pointer-events-none absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" aria-hidden />
      <Input type="search" aria-label={label} value={value} placeholder={placeholder} onChange={(e) => onChange(e.target.value)}
        className="rounded-full pl-10 pr-9 [&::-webkit-search-cancel-button]:hidden" />
      {value && (
        <button type="button" onClick={() => onChange('')} aria-label="Clear search"
          className="absolute right-2 top-1/2 -translate-y-1/2 rounded-full p-1 text-slate-400 hover:bg-slate-900/5 hover:text-slate-700">
          <X className="h-3.5 w-3.5" />
        </button>
      )}
    </div>
  );
}

/** Whole-number input with − and + buttons, kept within min and max. */
export function NumberStepper({ value, onChange, min = 0, max = Number.MAX_SAFE_INTEGER, step = 1, label, suffix, className }: {
  value: number; onChange: (value: number) => void; min?: number; max?: number; step?: number; label: string; suffix?: string; className?: string;
}) {
  const clamp = (n: number) => Math.min(max, Math.max(min, n));
  const btn = 'flex h-8 w-8 items-center justify-center rounded-full text-slate-600 hover:bg-white disabled:opacity-40 dark:text-slate-300 dark:hover:bg-white/10';
  return (
    <div className={cn('inline-flex items-center gap-1 glass-thin rounded-full p-1', className)}>
      <button type="button" className={btn} aria-label={`Fewer ${label}`} disabled={value <= min} onClick={() => onChange(clamp(value - step))}><Minus className="h-4 w-4" /></button>
      <input type="number" aria-label={label} value={value} min={min} max={max} step={step}
        onChange={(e) => { const n = Number(e.target.value); if (!Number.isNaN(n)) onChange(clamp(Math.round(n))); }}
        className="w-12 bg-transparent text-center text-sm tabular-nums text-slate-900 focus:outline-none dark:text-slate-100 [appearance:textfield] [&::-webkit-inner-spin-button]:appearance-none [&::-webkit-outer-spin-button]:appearance-none" />
      {suffix && <span className="pr-1 text-xs text-slate-500">{suffix}</span>}
      <button type="button" className={btn} aria-label={`More ${label}`} disabled={value >= max} onClick={() => onChange(clamp(value + step))}><Plus className="h-4 w-4" /></button>
    </div>
  );
}

/** Range slider with the filled part in the brand colour and the value shown. */
export function Slider({ value, onChange, min = 0, max = 100, step = 1, label, format = String, className }: {
  value: number; onChange: (value: number) => void; min?: number; max?: number; step?: number; label: string; format?: (n: number) => string; className?: string;
}) {
  const pct = max === min ? 0 : ((value - min) / (max - min)) * 100;
  return (
    <div className={className}>
      <div className="mb-1.5 flex items-center justify-between text-sm">
        <span className="font-medium text-slate-700 dark:text-slate-300">{label}</span>
        <span className="tabular-nums text-slate-500">{format(value)}</span>
      </div>
      <input type="range" aria-label={label} value={value} min={min} max={max} step={step} onChange={(e) => onChange(Number(e.target.value))}
        style={{ background: `linear-gradient(to right, rgb(var(--brand-600)) ${pct}%, rgba(15,23,42,0.1) ${pct}%)` }}
        className="h-1.5 w-full cursor-pointer appearance-none rounded-full focus:outline-none focus-visible:ring-2 focus-visible:ring-brand-400/50
          [&::-webkit-slider-thumb]:h-5 [&::-webkit-slider-thumb]:w-5 [&::-webkit-slider-thumb]:appearance-none [&::-webkit-slider-thumb]:rounded-full [&::-webkit-slider-thumb]:border [&::-webkit-slider-thumb]:border-slate-200 [&::-webkit-slider-thumb]:bg-white [&::-webkit-slider-thumb]:shadow-md
          [&::-moz-range-thumb]:h-5 [&::-moz-range-thumb]:w-5 [&::-moz-range-thumb]:rounded-full [&::-moz-range-thumb]:border [&::-moz-range-thumb]:border-slate-200 [&::-moz-range-thumb]:bg-white [&::-moz-range-thumb]:shadow-md" />
    </div>
  );
}

/** One box per digit; typing moves on, Backspace moves back, pasting a code fills every box. */
export function OtpInput({ value, onChange, length = 6, label = 'Verification code', disabled }: {
  value: string; onChange: (value: string) => void; length?: number; label?: string; disabled?: boolean;
}) {
  const refs = useRef<(HTMLInputElement | null)[]>([]);
  const digits = Array.from({ length }, (_, i) => value[i] ?? '');
  const focus = (i: number) => refs.current[Math.max(0, Math.min(length - 1, i))]?.focus();
  const setAt = (i: number, d: string) => {
    const next = digits.slice();
    next[i] = d;
    onChange(next.join('').slice(0, length));
  };
  const onKey = (i: number, e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Backspace' && !digits[i]) { e.preventDefault(); setAt(i - 1, ''); focus(i - 1); }
    else if (e.key === 'ArrowLeft') focus(i - 1);
    else if (e.key === 'ArrowRight') focus(i + 1);
  };
  const onPaste = (e: ClipboardEvent<HTMLInputElement>) => {
    const code = e.clipboardData.getData('text').replace(/\D/g, '').slice(0, length);
    if (!code) return;
    e.preventDefault();
    onChange(code);
    focus(code.length);
  };
  return (
    <div role="group" aria-label={label} className="flex gap-2">
      {digits.map((d, i) => (
        <input key={i} ref={(el) => { refs.current[i] = el; }} inputMode="numeric" autoComplete={i === 0 ? 'one-time-code' : 'off'} maxLength={1}
          aria-label={`Digit ${i + 1}`} value={d} disabled={disabled} onPaste={onPaste} onKeyDown={(e) => onKey(i, e)}
          onChange={(e) => { const c = e.target.value.replace(/\D/g, '').slice(-1); setAt(i, c); if (c) focus(i + 1); }}
          className="h-12 w-11 rounded-xl border border-white/70 bg-white/60 text-center text-lg tabular-nums text-slate-900 shadow-[inset_0_1px_2px_rgba(30,30,45,0.06)] backdrop-blur-md focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-400/40 dark:border-white/10 dark:bg-white/5 dark:text-slate-100" />
      ))}
    </div>
  );
}

/** From and to dates side by side; "to" can't be before "from". */
export function DateRangeInput({ from, to, onChange, label = 'Dates', min, max }: {
  from: string; to: string; onChange: (range: { from: string; to: string }) => void; label?: string; min?: string; max?: string;
}) {
  return (
    <div role="group" aria-label={label} className="flex items-center gap-2">
      <Input type="date" aria-label="From" value={from} min={min} max={to || max}
        onChange={(e) => onChange({ from: e.target.value, to: to && e.target.value > to ? e.target.value : to })} />
      <span className="text-slate-400">–</span>
      <Input type="date" aria-label="To" value={to} min={from || min} max={max} onChange={(e) => onChange({ from, to: e.target.value })} />
    </div>
  );
}

export interface PickOption { value: string; label: string; hint?: string }

/** Pick several from a list: chosen items show as chips, typing filters the list. */
export function MultiSelect({ options, value, onChange, label, placeholder = 'Type to filter', max }: {
  options: PickOption[]; value: string[]; onChange: (value: string[]) => void; label: string; placeholder?: string; max?: number;
}) {
  const [query, setQuery] = useState('');
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const chosen = options.filter((o) => value.includes(o.value));
  const list = useMemo(
    () => options.filter((o) => !value.includes(o.value) && o.label.toLowerCase().includes(query.trim().toLowerCase())),
    [options, value, query],
  );
  const full = max !== undefined && value.length >= max;
  const add = (v: string) => { if (!full) onChange([...value, v]); setQuery(''); setActive(0); };
  const onKey = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'ArrowDown') { e.preventDefault(); setOpen(true); setActive((a) => Math.min(list.length - 1, a + 1)); }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((a) => Math.max(0, a - 1)); }
    else if (e.key === 'Enter' && open && list[active]) { e.preventDefault(); add(list[active].value); }
    else if (e.key === 'Backspace' && !query && value.length) onChange(value.slice(0, -1));
    else if (e.key === 'Escape') setOpen(false);
  };
  return (
    <div className="relative" onBlur={(e) => { if (!e.currentTarget.contains(e.relatedTarget)) setOpen(false); }}>
      <div className="flex min-h-10 flex-wrap items-center gap-1.5 rounded-xl border border-white/70 bg-white/60 px-2 py-1.5 shadow-[inset_0_1px_2px_rgba(30,30,45,0.06)] backdrop-blur-md focus-within:border-brand-500 focus-within:ring-2 focus-within:ring-brand-400/40 dark:border-white/10 dark:bg-white/5">
        {chosen.map((o) => (
          <span key={o.value} className="inline-flex items-center gap-1 rounded-full bg-brand-200/70 py-0.5 pl-2.5 pr-1 text-xs text-slate-900 dark:bg-brand-950 dark:text-brand-200">
            {o.label}
            <button type="button" aria-label={`Remove ${o.label}`} onClick={() => onChange(value.filter((v) => v !== o.value))}
              className="rounded-full p-0.5 hover:bg-slate-900/10"><X className="h-3 w-3" /></button>
          </span>
        ))}
        <input role="combobox" aria-label={label} aria-expanded={open} aria-autocomplete="list" value={query} disabled={full}
          placeholder={full ? `Up to ${max}` : chosen.length ? '' : placeholder}
          onFocus={() => setOpen(true)} onChange={(e) => { setQuery(e.target.value); setOpen(true); setActive(0); }} onKeyDown={onKey}
          className="min-w-24 flex-1 bg-transparent px-1 text-sm text-slate-900 placeholder:text-slate-400 focus:outline-none dark:text-slate-100" />
        <ChevronDown className="h-4 w-4 text-slate-400" aria-hidden />
      </div>
      {open && !full && (
        <ul role="listbox" className="absolute z-30 mt-1.5 max-h-60 w-full overflow-y-auto glass-thick rounded-2xl p-1.5">
          {list.length === 0 && <li className="px-3 py-2 text-sm text-slate-500">Nothing matches</li>}
          {list.map((o, i) => (
            <li key={o.value} role="option" aria-selected={i === active} tabIndex={-1}
              onMouseDown={(e) => { e.preventDefault(); add(o.value); }} onMouseEnter={() => setActive(i)}
              className={cn('cursor-pointer rounded-xl px-3 py-2 text-sm', i === active ? 'bg-brand-200/60 text-slate-900 dark:bg-white/10 dark:text-slate-100' : 'text-slate-700 dark:text-slate-300')}>
              {o.label}{o.hint && <span className="ml-2 text-xs text-slate-500">{o.hint}</span>}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

/** Type to find one item from a list (autocomplete). */
export function Combobox({ options, value, onChange, label, placeholder = 'Type to search' }: {
  options: PickOption[]; value: string | null; onChange: (value: string | null) => void; label: string; placeholder?: string;
}) {
  const current = options.find((o) => o.value === value) ?? null;
  const [query, setQuery] = useState('');
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const list = options.filter((o) => o.label.toLowerCase().includes(query.trim().toLowerCase())).slice(0, 50);
  const pick = (o: PickOption) => { onChange(o.value); setQuery(''); setOpen(false); };
  return (
    <div className="relative" onBlur={(e) => { if (!e.currentTarget.contains(e.relatedTarget)) { setOpen(false); setQuery(''); } }}>
      <Input role="combobox" aria-label={label} aria-expanded={open} aria-autocomplete="list"
        value={open ? query : current?.label ?? ''} placeholder={current?.label ?? placeholder}
        onFocus={() => { setOpen(true); setActive(0); }}
        onChange={(e) => { setQuery(e.target.value); setOpen(true); setActive(0); }}
        onKeyDown={(e) => {
          if (e.key === 'ArrowDown') { e.preventDefault(); setActive((a) => Math.min(list.length - 1, a + 1)); }
          else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((a) => Math.max(0, a - 1)); }
          else if (e.key === 'Enter' && list[active]) { e.preventDefault(); pick(list[active]); }
          else if (e.key === 'Escape') setOpen(false);
        }}
        className="pr-16" />
      <div className="absolute right-2 top-1/2 flex -translate-y-1/2 items-center gap-1 text-slate-400">
        {current && <button type="button" aria-label="Clear" onClick={() => onChange(null)} className="rounded-full p-1 hover:bg-slate-900/5"><X className="h-3.5 w-3.5" /></button>}
        <ChevronDown className="h-4 w-4" aria-hidden />
      </div>
      {open && (
        <ul role="listbox" className="absolute z-30 mt-1.5 max-h-60 w-full overflow-y-auto glass-thick rounded-2xl p-1.5">
          {list.length === 0 && <li className="px-3 py-2 text-sm text-slate-500">Nothing matches</li>}
          {list.map((o, i) => (
            <li key={o.value} role="option" aria-selected={o.value === value} tabIndex={-1}
              onMouseDown={(e) => { e.preventDefault(); pick(o); }} onMouseEnter={() => setActive(i)}
              className={cn('flex cursor-pointer items-center justify-between rounded-xl px-3 py-2 text-sm', i === active ? 'bg-brand-200/60 text-slate-900 dark:bg-white/10 dark:text-slate-100' : 'text-slate-700 dark:text-slate-300')}>
              <span>{o.label}{o.hint && <span className="ml-2 text-xs text-slate-500">{o.hint}</span>}</span>
              {o.value === value && <Check className="h-4 w-4 text-brand-600" />}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
