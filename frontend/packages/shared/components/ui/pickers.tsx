'use client';

import * as Dialog from '@radix-ui/react-dialog';
import { Check, ChevronLeft, ChevronRight } from 'lucide-react';
import { useCallback, useEffect, useLayoutEffect, useRef, useState, type CSSProperties, type KeyboardEvent as ReactKeyboardEvent, type ReactNode, type RefObject } from 'react';
import { cn } from '../../lib/utils';

/** True on phones and tablets, where the system's own pickers suit touch better. */
export function useCoarsePointer(): boolean {
  const [coarse, setCoarse] = useState(false);
  useEffect(() => {
    if (typeof window === 'undefined' || !window.matchMedia) return;
    const mq = window.matchMedia('(pointer: coarse)');
    setCoarse(mq.matches);
    const on = () => setCoarse(mq.matches);
    mq.addEventListener?.('change', on);
    return () => mq.removeEventListener?.('change', on);
  }, []);
  return coarse;
}

/** Sets a form control's value the way typing would, so React, react-hook-form and plain listeners all see the change. */
export function setNativeValue(el: HTMLInputElement | HTMLSelectElement, value: string) {
  const proto = el instanceof HTMLSelectElement ? HTMLSelectElement.prototype : HTMLInputElement.prototype;
  Object.getOwnPropertyDescriptor(proto, 'value')?.set?.call(el, value);
  el.dispatchEvent(new Event('input', { bubbles: true }));
  el.dispatchEvent(new Event('change', { bubbles: true }));
}

/** Where to put a panel under (or, without room, over) its anchor, in viewport coordinates. */
function useAnchoredStyle(anchor: RefObject<HTMLElement | null>, open: boolean, panelHeight: number, matchWidth: boolean): CSSProperties {
  const [style, setStyle] = useState<CSSProperties>({ position: 'fixed', top: -9999, left: -9999 });
  const place = useCallback(() => {
    const el = anchor.current;
    if (!el) return;
    const r = el.getBoundingClientRect();
    const gap = 6;
    const below = window.innerHeight - r.bottom - gap;
    const up = below < Math.min(panelHeight, 240) && r.top > below;
    const width = matchWidth ? Math.max(r.width, 180) : undefined;
    const left = Math.min(Math.max(8, r.left), window.innerWidth - (width ?? 300) - 8);
    setStyle({
      position: 'fixed', left, width, zIndex: 70,
      ...(up ? { bottom: window.innerHeight - r.top + gap, maxHeight: r.top - gap - 8 } : { top: r.bottom + gap, maxHeight: below - 8 }),
    });
  }, [anchor, panelHeight, matchWidth]);
  useLayoutEffect(() => {
    if (!open) return;
    place();
    window.addEventListener('resize', place);
    window.addEventListener('scroll', place, true);
    return () => { window.removeEventListener('resize', place); window.removeEventListener('scroll', place, true); };
  }, [open, place]);
  return style;
}

/**
 * Scrolls the panel's own scroll areas with the mouse wheel. A modal dialog blocks wheel scrolling outside itself and this
 * panel is portaled outside it, so the panel scrolls by hand: the innermost scroll area under the pointer takes the wheel,
 * and the page behind never does.
 */
function wheelScroll(panel: HTMLElement | null) {
  if (!panel) return undefined;
  const onWheel = (e: WheelEvent) => {
    e.preventDefault();
    const step = e.deltaMode === 1 ? e.deltaY * 32 : e.deltaMode === 2 ? e.deltaY * panel.clientHeight : e.deltaY;
    for (let el = e.target as HTMLElement | null; el && panel.contains(el); el = el.parentElement) {
      const scrollable = el.scrollHeight > el.clientHeight + 1 && /(auto|scroll)/.test(getComputedStyle(el).overflowY);
      const atEdge = step < 0 ? el.scrollTop <= 0 : el.scrollTop + el.clientHeight >= el.scrollHeight - 1;
      if (scrollable && !atEdge) { el.scrollTop += step; return; }
      if (el === panel) return;
    }
  };
  panel.addEventListener('wheel', onWheel, { passive: false });
  return () => panel.removeEventListener('wheel', onWheel);
}

/**
 * A glass panel floating next to a field. Built on a non-modal Radix dialog so it works inside modal dialogs too
 * (Radix layers stack: clicks in it don't close the dialog underneath). Closes on outside click and Escape.
 */
function FloatingPanel({ open, onClose, anchor, label, height, matchWidth, children, className }: {
  open: boolean; onClose: () => void; anchor: RefObject<HTMLElement | null>; label: string; height: number; matchWidth?: boolean; children: ReactNode; className?: string;
}) {
  const style = useAnchoredStyle(anchor, open, height, !!matchWidth);
  const detach = useRef<(() => void) | undefined>(undefined);
  const contentRef = useCallback((el: HTMLDivElement | null) => { detach.current?.(); detach.current = wheelScroll(el); }, []);
  return (
    <Dialog.Root open={open} onOpenChange={(v) => !v && onClose()} modal={false}>
      <Dialog.Portal>
        <Dialog.Content ref={contentRef} style={style} aria-describedby={undefined}
          onOpenAutoFocus={(e) => e.preventDefault()}
          onCloseAutoFocus={(e) => { e.preventDefault(); anchor.current?.focus(); }}
          onInteractOutside={(e) => { if (anchor.current?.contains(e.target as Node)) e.preventDefault(); }}
          className={cn('glass-thick overflow-y-auto rounded-2xl p-1.5 text-sm focus:outline-none', className)}>
          <Dialog.Title className="sr-only">{label}</Dialog.Title>
          {children}
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}

interface Opt { value: string; label: string; disabled: boolean; group: string | null }

function readOptions(select: HTMLSelectElement): Opt[] {
  return Array.from(select.options).map((o) => ({
    value: o.value, label: o.label || o.text, disabled: o.disabled || (o.parentElement instanceof HTMLOptGroupElement && o.parentElement.disabled),
    group: o.parentElement instanceof HTMLOptGroupElement ? o.parentElement.label : null,
  }));
}

/**
 * Opens a glass list instead of the browser's own when a select is clicked or opened from the keyboard. The real select stays:
 * it keeps the label, the value, form libraries and arrow-key changes; only the drop-down is ours.
 */
export function useGlassSelect(ref: RefObject<HTMLSelectElement | null>, enabled: boolean) {
  const [open, setOpen] = useState(false);
  const [options, setOptions] = useState<Opt[]>([]);
  const [active, setActive] = useState(0);
  const typed = useRef({ text: '', at: 0 });
  const listRef = useRef<HTMLUListElement>(null);

  const show = useCallback(() => {
    const el = ref.current;
    if (!el || el.disabled) return;
    const opts = readOptions(el);
    setOptions(opts);
    setActive(Math.max(0, opts.findIndex((o) => o.value === el.value)));
    setOpen(true);
  }, [ref]);

  const choose = useCallback((o: Opt | undefined) => {
    const el = ref.current;
    if (!el || !o || o.disabled) return;
    setOpen(false);
    if (el.value !== o.value) setNativeValue(el, o.value);
    el.focus();
  }, [ref]);

  useEffect(() => {
    if (!open) return;
    listRef.current?.querySelector<HTMLElement>(`[data-index="${active}"]`)?.scrollIntoView?.({ block: "nearest" });
  }, [open, active]);

  const move = (from: number, step: number) => {
    let i = from;
    for (let n = 0; n < options.length; n++) {
      i = Math.min(options.length - 1, Math.max(0, i + step));
      if (!options[i]?.disabled) return i;
    }
    return from;
  };

  const onPanelKey = (e: ReactKeyboardEvent) => {
    if (e.key === 'ArrowDown') { e.preventDefault(); setActive((a) => move(a, 1)); }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((a) => move(a, -1)); }
    else if (e.key === 'Home') { e.preventDefault(); setActive(move(-1, 1)); }
    else if (e.key === 'End') { e.preventDefault(); setActive(move(options.length, -1)); }
    else if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); choose(options[active]); }
    else if (e.key === 'Tab') { setOpen(false); }
    else if (e.key.length === 1) {
      const now = Date.now();
      typed.current = { text: (now - typed.current.at < 700 ? typed.current.text : '') + e.key.toLowerCase(), at: now };
      const i = options.findIndex((o) => !o.disabled && o.label.toLowerCase().startsWith(typed.current.text));
      if (i >= 0) setActive(i);
    }
  };

  const triggerProps = enabled ? {
    onMouseDown: (e: React.MouseEvent<HTMLSelectElement>) => { if (e.button !== 0) return; e.preventDefault(); ref.current?.focus(); if (open) setOpen(false); else show(); },
    onKeyDown: (e: ReactKeyboardEvent<HTMLSelectElement>) => {
      if (e.key === 'Enter' || e.key === ' ' || e.key === 'F4' || (e.altKey && (e.key === 'ArrowDown' || e.key === 'ArrowUp'))) { e.preventDefault(); show(); }
      else if (open) onPanelKey(e);
    },
  } : {};

  const current = ref.current?.value;
  const panel = enabled ? (
    <FloatingPanel open={open} onClose={() => setOpen(false)} anchor={ref} label={ref.current?.getAttribute('aria-label') ?? 'Options'} height={Math.min(320, options.length * 38 + 12)} matchWidth>
      <ul ref={listRef} role="listbox" tabIndex={-1} autoFocus onKeyDown={onPanelKey} className="max-h-80 focus:outline-none"
        aria-activedescendant={`gs-${active}`}>
        {options.map((o, i) => {
          const head = o.group && o.group !== options[i - 1]?.group ? o.group : null;
          return (
            <li key={`${o.value}-${i}`} role="presentation">
              {head && <p className="px-3 pb-1 pt-2 text-xs text-slate-400">{head}</p>}
              <div id={`gs-${i}`} data-index={i} role="option" aria-selected={o.value === current} aria-disabled={o.disabled}
                onMouseEnter={() => !o.disabled && setActive(i)} onMouseDown={(e) => e.preventDefault()} onClick={() => choose(o)}
                className={cn('flex cursor-pointer items-center justify-between gap-3 rounded-xl px-3 py-2',
                  o.disabled ? 'cursor-not-allowed opacity-40' : i === active ? 'bg-brand-200/60 text-slate-900 dark:bg-white/10 dark:text-slate-100' : 'text-slate-700 dark:text-slate-300',
                  o.value === '' && 'text-slate-500')}>
                <span className="truncate">{o.label || ' '}</span>
                {o.value === current && <Check className="h-4 w-4 shrink-0 text-brand-600" />}
              </div>
            </li>
          );
        })}
      </ul>
    </FloatingPanel>
  ) : null;

  return { triggerProps, panel };
}

// ---------- Date picker

const pad = (n: number) => String(n).padStart(2, '0');
/** "2026-12-11" for a local date. */
export const isoDate = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
/** A "yyyy-MM-dd" string as a local date, or null. */
export function parseIso(s: string | undefined | null): Date | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(s ?? '');
  if (!m) return null;
  const d = new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]));
  return d.getMonth() === Number(m[2]) - 1 ? d : null;
}

/** The 42 days (6 weeks, Monday first) shown for a month. */
export function monthGrid(year: number, month: number): Date[] {
  const first = new Date(year, month, 1);
  const lead = (first.getDay() + 6) % 7;
  return Array.from({ length: 42 }, (_, i) => new Date(year, month, 1 - lead + i));
}

const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
const WEEK = ['Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa', 'Su'];

/** A glass calendar for a date input; picking a day writes it into the real input. */
export function DateCalendar({ value, min, max, onPick, autoFocus }: { value: string; min?: string; max?: string; onPick: (iso: string) => void; autoFocus?: boolean }) {
  const today = isoDate(new Date());
  const start = parseIso(value) ?? parseIso(min && min > today ? min : max && max < today ? max : today) ?? new Date();
  const [view, setView] = useState({ year: start.getFullYear(), month: start.getMonth() });
  const [mode, setMode] = useState<'days' | 'months' | 'years'>('days');
  const [focus, setFocus] = useState(isoDate(start));
  const grid = useRef<HTMLDivElement>(null);
  const allowed = (iso: string) => (!min || iso >= min) && (!max || iso <= max);
  // Opened by a click, focus stays in the field so a date can be typed; opened from the keyboard, the day takes focus.
  const keyboard = useRef(!!autoFocus);

  useEffect(() => {
    if (keyboard.current && mode === 'days') grid.current?.querySelector<HTMLButtonElement>(`[data-date="${focus}"]`)?.focus();
  }, [focus, mode, view]);

  const shiftFocus = (days: number) => {
    keyboard.current = true;
    const d = parseIso(focus)!;
    d.setDate(d.getDate() + days);
    setFocus(isoDate(d));
    setView({ year: d.getFullYear(), month: d.getMonth() });
  };
  const onDayKey = (e: ReactKeyboardEvent) => {
    const step = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 }[e.key];
    if (step) { e.preventDefault(); shiftFocus(step); }
    else if (e.key === 'PageUp' || e.key === 'PageDown') {
      e.preventDefault();
      keyboard.current = true;
      const d = parseIso(focus)!;
      d.setMonth(d.getMonth() + (e.key === 'PageUp' ? -1 : 1));
      setFocus(isoDate(d)); setView({ year: d.getFullYear(), month: d.getMonth() });
    }
  };
  const go = (months: number) => setView((v) => { const d = new Date(v.year, v.month + months, 1); return { year: d.getFullYear(), month: d.getMonth() }; });
  const navBtn = 'flex h-8 w-8 items-center justify-center rounded-full text-slate-600 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10';
  const decade = Math.floor(view.year / 12) * 12;

  return (
    <div className="w-72 p-2">
      <div className="mb-2 flex items-center justify-between">
        <button type="button" className={navBtn} aria-label="Previous" onClick={() => (mode === 'days' ? go(-1) : mode === 'months' ? setView((v) => ({ ...v, year: v.year - 1 })) : setView((v) => ({ ...v, year: v.year - 12 })))}><ChevronLeft className="h-4 w-4" /></button>
        <button type="button" onClick={() => setMode(mode === 'days' ? 'months' : 'years')}
          className="rounded-full px-3 py-1 text-sm font-medium text-slate-900 hover:bg-white dark:text-slate-100 dark:hover:bg-white/10" aria-label="Choose month and year">
          {mode === 'days' ? `${MONTHS[view.month]} ${view.year}` : mode === 'months' ? view.year : `${decade} – ${decade + 11}`}
        </button>
        <button type="button" className={navBtn} aria-label="Next" onClick={() => (mode === 'days' ? go(1) : mode === 'months' ? setView((v) => ({ ...v, year: v.year + 1 })) : setView((v) => ({ ...v, year: v.year + 12 })))}><ChevronRight className="h-4 w-4" /></button>
      </div>
      {mode === 'days' && (
        <>
          <div className="grid grid-cols-7 text-center text-[11px] text-slate-400">{WEEK.map((w) => <span key={w} className="py-1">{w}</span>)}</div>
          <div ref={grid} role="grid" className="grid grid-cols-7 gap-0.5" onKeyDown={onDayKey}>
            {monthGrid(view.year, view.month).map((d) => {
              const iso = isoDate(d);
              const out = d.getMonth() !== view.month;
              const on = iso === value;
              const ok = allowed(iso);
              return (
                <button key={iso} type="button" data-date={iso} role="gridcell" aria-selected={on} disabled={!ok} tabIndex={iso === focus ? 0 : -1}
                  onClick={() => onPick(iso)}
                  className={cn('flex h-9 items-center justify-center rounded-full text-sm tabular-nums transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-brand-400/60 disabled:cursor-not-allowed disabled:opacity-30',
                    on ? 'bg-brand-600 text-white on-brand' : iso === today ? 'font-semibold text-slate-900 ring-1 ring-brand-600/40 dark:text-slate-100' : out ? 'text-slate-400' : 'text-slate-700 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10')}>
                  {d.getDate()}
                </button>
              );
            })}
          </div>
          <div className="mt-2 flex justify-between border-t border-slate-900/5 pt-2 dark:border-white/10">
            <button type="button" className="rounded-full px-3 py-1 text-xs text-slate-600 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10" onClick={() => onPick('')}>Clear</button>
            <button type="button" disabled={!allowed(today)} className="rounded-full px-3 py-1 text-xs font-medium text-slate-900 hover:bg-white disabled:opacity-40 dark:text-slate-100 dark:hover:bg-white/10" onClick={() => onPick(today)}>Today</button>
          </div>
        </>
      )}
      {mode === 'months' && (
        <div className="grid grid-cols-3 gap-1">
          {MONTHS.map((m, i) => (
            <button key={m} type="button" onClick={() => { setView((v) => ({ ...v, month: i })); setMode('days'); }}
              className={cn('rounded-xl py-2.5 text-sm', i === view.month ? 'bg-brand-600 text-white on-brand' : 'text-slate-700 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10')}>{m.slice(0, 3)}</button>
          ))}
        </div>
      )}
      {mode === 'years' && (
        <div className="grid grid-cols-3 gap-1">
          {Array.from({ length: 12 }, (_, i) => decade + i).map((y) => (
            <button key={y} type="button" onClick={() => { setView((v) => ({ ...v, year: y })); setMode('months'); }}
              className={cn('rounded-xl py-2.5 text-sm tabular-nums', y === view.year ? 'bg-brand-600 text-white on-brand' : 'text-slate-700 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10')}>{y}</button>
          ))}
        </div>
      )}
    </div>
  );
}

/** Opens a glass calendar for a date input (click, Alt+Down or F4); the input itself stays for typing and forms. */
export function useGlassDate(ref: RefObject<HTMLInputElement | null>, enabled: boolean) {
  const [open, setOpen] = useState<false | 'mouse' | 'keyboard'>(false);
  const [snapshot, setSnapshot] = useState({ value: '', min: undefined as string | undefined, max: undefined as string | undefined });
  const show = (how: 'mouse' | 'keyboard') => {
    const el = ref.current;
    if (!el || el.disabled || el.readOnly) return;
    setSnapshot({ value: el.value, min: el.min || undefined, max: el.max || undefined });
    setOpen(how);
  };
  const pick = (iso: string) => {
    const el = ref.current;
    setOpen(false);
    if (el && el.value !== iso) setNativeValue(el, iso);
  };
  const inputProps = enabled ? {
    onMouseDown: (e: React.MouseEvent<HTMLInputElement>) => { if (e.button === 0 && !open) show('mouse'); },
    onKeyDown: (e: ReactKeyboardEvent<HTMLInputElement>) => {
      if (e.key === 'F4' || (e.altKey && e.key === 'ArrowDown')) { e.preventDefault(); show('keyboard'); }
      else if (e.key === 'Enter' && open) { e.preventDefault(); setOpen(false); }
    },
  } : {};
  const panel = enabled ? (
    <FloatingPanel open={!!open} onClose={() => setOpen(false)} anchor={ref} label="Choose a date" height={360}>
      {open && <DateCalendar value={snapshot.value} min={snapshot.min} max={snapshot.max} onPick={pick} autoFocus={open === 'keyboard'} />}
    </FloatingPanel>
  ) : null;
  return { inputProps, panel };
}

// ---------- Time picker

/** Whether this browser's language shows times on a 24-hour clock. */
export function uses24Hour(): boolean {
  try {
    const cycle = new Intl.DateTimeFormat(undefined, { hour: 'numeric' }).resolvedOptions().hourCycle;
    return cycle === 'h23' || cycle === 'h24';
  } catch {
    return false;
  }
}

/** "18:05" (or "18:05:30") as hours and minutes, or null. */
export function parseTime(s: string | undefined | null): { h: number; m: number; rest: string } | null {
  const t = /^(\d{2}):(\d{2})(:\d{2}(?:\.\d+)?)?$/.exec(s ?? '');
  if (!t) return null;
  const h = Number(t[1]);
  const m = Number(t[2]);
  return h < 24 && m < 60 ? { h, m, rest: t[3] ?? '' } : null;
}

/** Hours and minutes as the input's "HH:mm" value. */
export const timeValue = (h: number, m: number) => `${pad(h)}:${pad(m)}`;

function TimeColumn({ label, items, selected, onPick }: { label: string; items: { value: number; text: string }[]; selected: number | null; onPick: (v: number) => void }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const el = ref.current?.querySelector<HTMLElement>('[aria-selected="true"]');
    if (el && ref.current) ref.current.scrollTop = el.offsetTop - ref.current.clientHeight / 2 + el.clientHeight / 2;
  }, [selected]);
  return (
    <div ref={ref} role="listbox" aria-label={label} className="h-56 w-[4.5rem] overflow-y-auto overscroll-contain px-1">
      {items.map((it) => (
        <button key={it.value} type="button" role="option" aria-selected={it.value === selected} onClick={() => onPick(it.value)}
          className={cn('my-0.5 flex h-9 w-full items-center justify-center rounded-xl text-sm tabular-nums transition-colors',
            it.value === selected ? 'bg-brand-600 text-white on-brand shadow-sm' : 'text-slate-700 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10')}>
          {it.text}
        </button>
      ))}
    </div>
  );
}

/** Hour, minute and (on a 12-hour clock) AM/PM columns; every pick writes the time at once. */
export function TimePanel({ value, onPick, onDone, h24 }: { value: string; onPick: (v: string) => void; onDone: () => void; h24: boolean }) {
  const parsed = parseTime(value);
  const [t, setT] = useState(parsed ? { h: parsed.h, m: parsed.m } : null);
  const set = (h: number, m: number) => { setT({ h, m }); onPick(timeValue(h, m)); };
  const hour = t?.h ?? null;
  const pm = hour !== null && hour >= 12;
  const hours = h24
    ? Array.from({ length: 24 }, (_, i) => ({ value: i, text: pad(i) }))
    : Array.from({ length: 12 }, (_, i) => ({ value: i === 0 ? 12 : i, text: pad(i === 0 ? 12 : i) }));
  const shownHour = hour === null ? null : h24 ? hour : hour % 12 === 0 ? 12 : hour % 12;
  const minutes = Array.from({ length: 60 }, (_, i) => ({ value: i, text: pad(i) }));
  const pickHour = (v: number) => set(h24 ? v : (v % 12) + (pm ? 12 : 0), t?.m ?? 0);
  const pickHalf = (v: number) => { const base = hour ?? 9; set((base % 12) + (v === 1 ? 12 : 0), t?.m ?? 0); };
  const now = () => { const d = new Date(); set(d.getHours(), d.getMinutes()); };
  return (
    <div className="p-1">
      <div className="flex gap-1">
        <TimeColumn label="Hour" items={hours} selected={shownHour} onPick={pickHour} />
        <TimeColumn label="Minute" items={minutes} selected={t?.m ?? null} onPick={(m) => set(hour ?? (h24 ? 9 : 9), m)} />
        {!h24 && <TimeColumn label="AM or PM" items={[{ value: 0, text: 'AM' }, { value: 1, text: 'PM' }]} selected={hour === null ? null : pm ? 1 : 0} onPick={pickHalf} />}
      </div>
      <div className="mt-1.5 flex justify-between border-t border-slate-900/5 px-1 pt-2 dark:border-white/10">
        <button type="button" className="rounded-full px-3 py-1 text-xs text-slate-600 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10" onClick={now}>Now</button>
        <button type="button" className="rounded-full bg-brand-600 px-3 py-1 text-xs font-medium text-white on-brand" onClick={onDone}>Done</button>
      </div>
    </div>
  );
}

/** Opens the glass time panel for a time input (click, Alt+Down or F4); typing in the input still works. */
export function useGlassTime(ref: RefObject<HTMLInputElement | null>, enabled: boolean) {
  const [open, setOpen] = useState(false);
  const [start, setStart] = useState('');
  const h24 = useRef(uses24Hour());
  const show = () => {
    const el = ref.current;
    if (!el || el.disabled || el.readOnly) return;
    setStart(el.value);
    setOpen(true);
  };
  const write = (v: string) => { const el = ref.current; if (el && el.value !== v) setNativeValue(el, v); };
  const inputProps = enabled ? {
    onMouseDown: (e: React.MouseEvent<HTMLInputElement>) => { if (e.button === 0 && !open) show(); },
    onKeyDown: (e: ReactKeyboardEvent<HTMLInputElement>) => {
      if (e.key === 'F4' || (e.altKey && e.key === 'ArrowDown')) { e.preventDefault(); show(); }
      else if (e.key === 'Enter' && open) { e.preventDefault(); setOpen(false); }
    },
  } : {};
  const panel = enabled ? (
    <FloatingPanel open={open} onClose={() => setOpen(false)} anchor={ref} label="Choose a time" height={290}>
      {open && <TimePanel value={start} onPick={write} onDone={() => setOpen(false)} h24={h24.current} />}
    </FloatingPanel>
  ) : null;
  return { inputProps, panel };
}

// ---------- Month and date-time pickers

/** A glass year-and-month grid for a month input ("2026-12"). */
export function MonthPanel({ value, min, max, onPick }: { value: string; min?: string; max?: string; onPick: (v: string) => void }) {
  const now = new Date();
  const thisMonth = `${now.getFullYear()}-${pad(now.getMonth() + 1)}`;
  const m = /^(\d{4})-(\d{2})$/.exec(value);
  const [year, setYear] = useState(m ? Number(m[1]) : now.getFullYear());
  const allowed = (v: string) => (!min || v >= min) && (!max || v <= max);
  const navBtn = 'flex h-8 w-8 items-center justify-center rounded-full text-slate-600 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10';
  return (
    <div className="w-72 p-2">
      <div className="mb-2 flex items-center justify-between">
        <button type="button" className={navBtn} aria-label="Previous year" onClick={() => setYear((y) => y - 1)}><ChevronLeft className="h-4 w-4" /></button>
        <span className="text-sm font-medium tabular-nums text-slate-900 dark:text-slate-100">{year}</span>
        <button type="button" className={navBtn} aria-label="Next year" onClick={() => setYear((y) => y + 1)}><ChevronRight className="h-4 w-4" /></button>
      </div>
      <div role="grid" aria-label={`Months of ${year}`} className="grid grid-cols-3 gap-1">
        {MONTHS.map((name, i) => {
          const v = `${year}-${pad(i + 1)}`;
          const on = v === value;
          return (
            <button key={name} type="button" role="gridcell" aria-selected={on} aria-label={`${name} ${year}`} disabled={!allowed(v)} onClick={() => onPick(v)}
              className={cn('rounded-xl py-2.5 text-sm transition-colors disabled:cursor-not-allowed disabled:opacity-30',
                on ? 'bg-brand-600 text-white on-brand' : v === thisMonth ? 'font-semibold text-slate-900 ring-1 ring-brand-600/40 dark:text-slate-100' : 'text-slate-700 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10')}>
              {name.slice(0, 3)}
            </button>
          );
        })}
      </div>
      <div className="mt-2 flex justify-between border-t border-slate-900/5 pt-2 dark:border-white/10">
        <button type="button" className="rounded-full px-3 py-1 text-xs text-slate-600 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10" onClick={() => onPick('')}>Clear</button>
        <button type="button" disabled={!allowed(thisMonth)} className="rounded-full px-3 py-1 text-xs font-medium text-slate-900 hover:bg-white disabled:opacity-40 dark:text-slate-100 dark:hover:bg-white/10" onClick={() => onPick(thisMonth)}>This month</button>
      </div>
    </div>
  );
}

/** A calendar beside hour and minute columns for a date-time input ("2026-12-11T14:30"). */
export function DateTimePanel({ value, min, max, onPick, onDone, h24 }: { value: string; min?: string; max?: string; onPick: (v: string) => void; onDone: () => void; h24: boolean }) {
  const [date, setDate] = useState(value.slice(0, 10));
  const [time, setTime] = useState(value.slice(11, 16));
  const write = (d: string, t: string) => { setDate(d); setTime(t); onPick(d ? `${d}T${t || '09:00'}` : ''); };
  return (
    <div className="flex flex-col sm:flex-row">
      <DateCalendar value={date} min={min?.slice(0, 10)} max={max?.slice(0, 10)} onPick={(d) => write(d, time)} />
      <div className="border-t border-slate-900/5 sm:border-l sm:border-t-0 dark:border-white/10">
        <TimePanel value={time} h24={h24} onDone={onDone} onPick={(t) => write(date || isoDate(new Date()), t)} />
      </div>
    </div>
  );
}

/** Shared open/close wiring for a glass panel on an input (click, Alt+Down or F4); typing in the input still works. */
function useGlassPanel(ref: RefObject<HTMLInputElement | null>, enabled: boolean, label: string, height: number,
  render: (s: { value: string; min?: string; max?: string }, write: (v: string) => void, close: () => void) => ReactNode) {
  const [open, setOpen] = useState(false);
  const [snapshot, setSnapshot] = useState<{ value: string; min?: string; max?: string }>({ value: '' });
  const show = () => {
    const el = ref.current;
    if (!el || el.disabled || el.readOnly) return;
    setSnapshot({ value: el.value, min: el.min || undefined, max: el.max || undefined });
    setOpen(true);
  };
  const close = () => setOpen(false);
  const write = (v: string) => { const el = ref.current; if (el && el.value !== v) setNativeValue(el, v); };
  const inputProps = enabled ? {
    onMouseDown: (e: React.MouseEvent<HTMLInputElement>) => { if (e.button === 0 && !open) show(); },
    onKeyDown: (e: ReactKeyboardEvent<HTMLInputElement>) => {
      if (e.key === 'F4' || (e.altKey && e.key === 'ArrowDown')) { e.preventDefault(); show(); }
      else if (e.key === 'Enter' && open) { e.preventDefault(); close(); }
    },
  } : {};
  const panel = enabled ? (
    <FloatingPanel open={open} onClose={close} anchor={ref} label={label} height={height}>
      {open && render(snapshot, write, close)}
    </FloatingPanel>
  ) : null;
  return { inputProps, panel };
}

/** Glass month grid for a month input. */
export function useGlassMonth(ref: RefObject<HTMLInputElement | null>, enabled: boolean) {
  return useGlassPanel(ref, enabled, 'Choose a month', 260, (s, write, close) =>
    <MonthPanel value={s.value} min={s.min} max={s.max} onPick={(v) => { write(v); close(); }} />);
}

/** Glass calendar and time columns for a date-time input. */
export function useGlassDateTime(ref: RefObject<HTMLInputElement | null>, enabled: boolean) {
  const h24 = useRef(uses24Hour());
  return useGlassPanel(ref, enabled, 'Choose a date and time', 360, (s, write, close) =>
    <DateTimePanel value={s.value} min={s.min} max={s.max} onPick={write} onDone={close} h24={h24.current} />);
}
