'use client';

import { ChevronDown } from 'lucide-react';
import { useEffect, useId, useRef, useState, type ReactNode } from 'react';
import { cn } from '../../lib/utils';

/** "Asha Test" → "AT". */
export function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  const first = parts[0]?.[0] ?? '';
  const last = parts.length > 1 ? parts[parts.length - 1]?.[0] ?? '' : '';
  return (first + last).toUpperCase() || '?';
}

const avatarSizes = { sm: 'h-7 w-7 text-[11px]', md: 'h-9 w-9 text-xs', lg: 'h-14 w-14 text-lg' } as const;

/** A photo, or the person's initials on a soft disc. */
export function Avatar({ name, src, size = 'md', className }: { name: string; src?: string | null; size?: keyof typeof avatarSizes; className?: string }) {
  return (
    <span title={name} className={cn('inline-flex shrink-0 items-center justify-center overflow-hidden rounded-full bg-brand-200 font-medium text-slate-800 ring-2 ring-white/80 dark:bg-white/10 dark:text-slate-100 dark:ring-white/10', avatarSizes[size], className)}>
      {src ? <img src={src} alt={name} className="h-full w-full object-cover" /> : <span aria-label={name}>{initials(name)}</span>}
    </span>
  );
}

/** Overlapping avatars with "+3" for the rest. */
export function AvatarGroup({ names, max = 4, size = 'sm' }: { names: string[]; max?: number; size?: keyof typeof avatarSizes }) {
  const shown = names.slice(0, max);
  const rest = names.length - shown.length;
  return (
    <span className="flex -space-x-2">
      {shown.map((n, i) => <Avatar key={`${n}-${i}`} name={n} size={size} />)}
      {rest > 0 && <span title={names.slice(max).join(', ')} className={cn('inline-flex items-center justify-center rounded-full bg-slate-900/10 font-medium text-slate-700 ring-2 ring-white/80 dark:bg-white/10 dark:text-slate-200', avatarSizes[size])}>+{rest}</span>}
    </span>
  );
}

/** A hairline, optionally with a label in the middle. */
export function Divider({ label, className }: { label?: string; className?: string }) {
  if (!label) return <hr className={cn('my-5 border-0 border-t border-slate-900/[0.07] dark:border-white/10', className)} />;
  return (
    <div className={cn('my-5 flex items-center gap-3 text-xs text-slate-400', className)} role="separator">
      <span className="h-px flex-1 bg-slate-900/[0.07] dark:bg-white/10" />{label}<span className="h-px flex-1 bg-slate-900/[0.07] dark:bg-white/10" />
    </div>
  );
}

const progressTones = { brand: 'bg-brand-600', success: 'bg-emerald-500', warning: 'bg-amber-500', danger: 'bg-red-500' } as const;

/** A thin bar showing how far along something is (0 to 100). */
export function ProgressBar({ value, label, tone = 'brand', showValue = true }: { value: number; label: string; tone?: keyof typeof progressTones; showValue?: boolean }) {
  const v = Math.max(0, Math.min(100, value));
  return (
    <div>
      <div className="mb-1.5 flex justify-between text-sm">
        <span className="text-slate-700 dark:text-slate-300">{label}</span>
        {showValue && <span className="tabular-nums text-slate-500">{Math.round(v)}%</span>}
      </div>
      <div role="progressbar" aria-label={label} aria-valuenow={Math.round(v)} aria-valuemin={0} aria-valuemax={100} className="h-2 overflow-hidden rounded-full bg-slate-900/[0.07] dark:bg-white/10">
        <div className={cn('h-full rounded-full transition-[width] duration-500', progressTones[tone])} style={{ width: `${v}%` }} />
      </div>
    </div>
  );
}

/** A ring with the percentage in the middle. */
export function ProgressRing({ value, label, size = 88 }: { value: number; label: string; size?: number }) {
  const v = Math.max(0, Math.min(100, value));
  const r = size / 2 - 6;
  const c = 2 * Math.PI * r;
  return (
    <div role="progressbar" aria-label={label} aria-valuenow={Math.round(v)} aria-valuemin={0} aria-valuemax={100} className="relative inline-flex" style={{ width: size, height: size }}>
      <svg width={size} height={size} className="-rotate-90">
        <circle cx={size / 2} cy={size / 2} r={r} fill="none" strokeWidth={6} className="stroke-slate-900/[0.07] dark:stroke-white/10" />
        <circle cx={size / 2} cy={size / 2} r={r} fill="none" strokeWidth={6} strokeLinecap="round" strokeDasharray={c} strokeDashoffset={c * (1 - v / 100)}
          className="stroke-brand-600 transition-[stroke-dashoffset] duration-500" />
      </svg>
      <span className="absolute inset-0 flex items-center justify-center text-lg font-light tabular-nums text-slate-900 dark:text-slate-100">{Math.round(v)}%</span>
    </div>
  );
}

/** A small label shown on hover or keyboard focus. */
export function Tooltip({ content, children, side = 'top' }: { content: ReactNode; children: ReactNode; side?: 'top' | 'bottom' }) {
  const id = useId();
  return (
    <span className="group relative inline-flex" aria-describedby={id}>
      {children}
      <span id={id} role="tooltip"
        className={cn('pointer-events-none absolute left-1/2 z-50 w-max max-w-56 -translate-x-1/2 rounded-xl bg-ink px-2.5 py-1.5 text-xs text-white opacity-0 shadow-lg transition-opacity group-focus-within:opacity-100 group-hover:opacity-100 dark:bg-white dark:text-slate-900',
          side === 'top' ? 'bottom-full mb-2' : 'top-full mt-2')}>
        {content}
      </span>
    </span>
  );
}

/** A glass panel that opens next to its button; closes on outside click or Escape. */
export function Popover({ trigger, children, align = 'start', label }: { trigger: (props: { open: boolean; toggle: () => void }) => ReactNode; children: ReactNode; align?: 'start' | 'end'; label: string }) {
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => { if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false); };
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') setOpen(false); };
    document.addEventListener('mousedown', onDown);
    document.addEventListener('keydown', onKey);
    return () => { document.removeEventListener('mousedown', onDown); document.removeEventListener('keydown', onKey); };
  }, [open]);
  return (
    <div ref={ref} className="relative inline-block">
      {trigger({ open, toggle: () => setOpen((o) => !o) })}
      {open && (
        <div role="dialog" aria-label={label} className={cn('absolute z-40 mt-2 w-72 glass-thick rounded-2xl p-4', align === 'end' ? 'right-0' : 'left-0')}>
          {children}
        </div>
      )}
    </div>
  );
}

/** Sections that fold open one at a time (or several, with `multiple`). */
export function Accordion({ items, multiple, defaultOpen = [] }: { items: { id: string; title: ReactNode; content: ReactNode }[]; multiple?: boolean; defaultOpen?: string[] }) {
  const [open, setOpen] = useState<string[]>(defaultOpen);
  const toggle = (id: string) => setOpen((o) => o.includes(id) ? o.filter((x) => x !== id) : multiple ? [...o, id] : [id]);
  return (
    <div className="divide-y divide-slate-900/5 dark:divide-white/10">
      {items.map((it) => {
        const on = open.includes(it.id);
        return (
          <div key={it.id}>
            <button type="button" aria-expanded={on} aria-controls={`acc-${it.id}`} onClick={() => toggle(it.id)}
              className="flex w-full items-center justify-between gap-4 py-3.5 text-left text-sm font-medium text-slate-900 dark:text-slate-100">
              {it.title}
              <ChevronDown className={cn('h-4 w-4 shrink-0 text-slate-400 transition-transform', on && 'rotate-180')} />
            </button>
            <div id={`acc-${it.id}`} hidden={!on} className="pb-4 text-sm text-slate-600 dark:text-slate-400">{it.content}</div>
          </div>
        );
      })}
    </div>
  );
}

const dotTones = { brand: 'bg-brand-600', success: 'bg-emerald-500', warning: 'bg-amber-500', danger: 'bg-red-500', neutral: 'bg-slate-300 dark:bg-slate-600' } as const;

/** A vertical list of events, newest first: what happened, when, and who. */
export function Timeline({ items }: { items: { id: string; title: ReactNode; time: string; body?: ReactNode; tone?: keyof typeof dotTones }[] }) {
  return (
    <ol className="relative ml-1.5 border-l border-slate-900/10 dark:border-white/10">
      {items.map((it) => (
        <li key={it.id} className="mb-5 ml-5 last:mb-0">
          <span className={cn('absolute -left-[5px] mt-1.5 h-2.5 w-2.5 rounded-full ring-4 ring-white/70 dark:ring-slate-900', dotTones[it.tone ?? 'brand'])} />
          <div className="flex flex-wrap items-baseline justify-between gap-x-3">
            <p className="text-sm font-medium text-slate-900 dark:text-slate-100">{it.title}</p>
            <time className="text-xs text-slate-500">{it.time}</time>
          </div>
          {it.body && <div className="mt-0.5 text-sm text-slate-600 dark:text-slate-400">{it.body}</div>}
        </li>
      ))}
    </ol>
  );
}

/** Label/value pairs, e.g. an employee's details. */
export function KeyValueList({ items, columns = 2 }: { items: { label: string; value: ReactNode }[]; columns?: 1 | 2 | 3 }) {
  return (
    <dl className={cn('grid gap-x-8 gap-y-4', columns === 1 ? 'grid-cols-1' : columns === 2 ? 'sm:grid-cols-2' : 'sm:grid-cols-3')}>
      {items.map((it) => (
        <div key={it.label}>
          <dt className="text-xs text-slate-500">{it.label}</dt>
          <dd className="mt-0.5 text-sm text-slate-900 dark:text-slate-100">{it.value ?? '—'}</dd>
        </div>
      ))}
    </dl>
  );
}

/** A coloured dot with a word, for states in tables ("Present", "On leave"). Never colour alone. */
export function StatusDot({ tone = 'neutral', children }: { tone?: keyof typeof dotTones; children: ReactNode }) {
  return <span className="inline-flex items-center gap-1.5 text-sm text-slate-700 dark:text-slate-300"><span className={cn('h-2 w-2 rounded-full', dotTones[tone])} />{children}</span>;
}

/** A keyboard key, e.g. Ctrl K. */
export function Kbd({ children }: { children: ReactNode }) {
  return <kbd className="rounded-md border border-slate-900/10 bg-white/70 px-1.5 py-0.5 font-sans text-[11px] text-slate-600 shadow-[0_1px_0_rgba(15,23,42,0.08)] dark:border-white/10 dark:bg-white/10 dark:text-slate-300">{children}</kbd>;
}
