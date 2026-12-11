'use client';

import * as Dropdown from '@radix-ui/react-dropdown-menu';
import { Check, ChevronLeft, ChevronRight, MoreHorizontal } from 'lucide-react';
import Link from 'next/link';
import { Fragment, type ReactNode } from 'react';
import { cn } from '../../lib/utils';

/** "Home / Employees / Asha": the last crumb is the current page and isn't a link. */
export function Breadcrumbs({ items }: { items: { label: string; href?: string }[] }) {
  return (
    <nav aria-label="Breadcrumb" className="mb-3 text-sm">
      <ol className="flex flex-wrap items-center gap-1.5 text-slate-500">
        {items.map((it, i) => {
          const last = i === items.length - 1;
          return (
            <Fragment key={`${it.label}-${i}`}>
              <li>
                {it.href && !last
                  ? <Link href={it.href} className="rounded-full px-1 hover:text-slate-900 dark:hover:text-slate-100">{it.label}</Link>
                  : <span aria-current={last ? 'page' : undefined} className={last ? 'text-slate-900 dark:text-slate-100' : undefined}>{it.label}</span>}
              </li>
              {!last && <li aria-hidden><ChevronRight className="h-3.5 w-3.5 text-slate-400" /></li>}
            </Fragment>
          );
        })}
      </ol>
    </nav>
  );
}

/** "← Back to employees". */
export function BackLink({ href, children }: { href: string; children: ReactNode }) {
  return (
    <Link href={href} className="mb-3 inline-flex items-center gap-1 rounded-full py-1 pr-3 text-sm text-slate-500 hover:text-slate-900 dark:hover:text-slate-100">
      <ChevronLeft className="h-4 w-4" />{children}
    </Link>
  );
}

/** Which page numbers to show: always the first and last, two either side of the current, gaps as null. */
export function pageWindow(page: number, pages: number): (number | null)[] {
  if (pages <= 7) return Array.from({ length: pages }, (_, i) => i + 1);
  const out: (number | null)[] = [1];
  const lo = Math.max(2, Math.min(page - 1, pages - 4));
  const hi = Math.min(pages - 1, Math.max(page + 1, 5));
  if (lo > 2) out.push(null);
  for (let p = lo; p <= hi; p++) out.push(p);
  if (hi < pages - 1) out.push(null);
  out.push(pages);
  return out;
}

/** Numbered pages with previous and next. */
export function Pagination({ page, pages, onPage }: { page: number; pages: number; onPage: (page: number) => void }) {
  if (pages <= 1) return null;
  const btn = 'flex h-9 min-w-9 items-center justify-center rounded-full px-2 text-sm tabular-nums transition-colors disabled:opacity-40';
  return (
    <nav aria-label="Pages" className="inline-flex items-center gap-1 glass-thin rounded-full p-1">
      <button type="button" className={cn(btn, 'hover:bg-white dark:hover:bg-white/10')} disabled={page <= 1} onClick={() => onPage(page - 1)} aria-label="Previous page">
        <ChevronLeft className="h-4 w-4" />
      </button>
      {pageWindow(page, pages).map((p, i) => p === null
        ? <span key={`gap-${i}`} className="px-1 text-slate-400"><MoreHorizontal className="h-4 w-4" /></span>
        : (
          <button key={p} type="button" onClick={() => onPage(p)} aria-current={p === page ? 'page' : undefined}
            className={cn(btn, p === page ? 'bg-brand-600 text-white on-brand shadow-sm' : 'text-slate-600 hover:bg-white dark:text-slate-300 dark:hover:bg-white/10')}>
            {p}
          </button>
        ))}
      <button type="button" className={cn(btn, 'hover:bg-white dark:hover:bg-white/10')} disabled={page >= pages} onClick={() => onPage(page + 1)} aria-label="Next page">
        <ChevronRight className="h-4 w-4" />
      </button>
    </nav>
  );
}

/** Steps of a wizard: done steps get a tick, the current one is filled. Clicking a done step goes back to it. */
export function Stepper({ steps, current, onStep }: { steps: string[]; current: number; onStep?: (index: number) => void }) {
  return (
    <ol className="flex w-full items-center gap-2" aria-label="Progress">
      {steps.map((s, i) => {
        const done = i < current;
        const now = i === current;
        const dot = (
          <span className={cn('flex h-8 w-8 shrink-0 items-center justify-center rounded-full text-sm tabular-nums transition-colors',
            done ? 'bg-brand-600 text-white on-brand' : now ? 'bg-brand-300 text-slate-900 ring-4 ring-brand-300/30' : 'glass-thin text-slate-500')}>
            {done ? <Check className="h-4 w-4" /> : i + 1}
          </span>
        );
        return (
          <li key={s} className="flex min-w-0 flex-1 items-center gap-2" aria-current={now ? 'step' : undefined}>
            {done && onStep
              ? <button type="button" onClick={() => onStep(i)} className="flex min-w-0 items-center gap-2" aria-label={`Back to ${s}`}>{dot}<span className="truncate text-sm text-slate-700 dark:text-slate-300">{s}</span></button>
              : <>{dot}<span className={cn('truncate text-sm', now ? 'font-medium text-slate-900 dark:text-slate-100' : 'text-slate-500')}>{s}</span></>}
            {i < steps.length - 1 && <span className={cn('h-px min-w-4 flex-1', done ? 'bg-brand-600' : 'bg-slate-900/10 dark:bg-white/10')} />}
          </li>
        );
      })}
    </ol>
  );
}

export interface MenuItem { label: string; onSelect: () => void; icon?: ReactNode; danger?: boolean; disabled?: boolean; checked?: boolean }

/** A glass drop-down menu opened from any button (row actions, "More", sort order). */
export function Menu({ trigger, items, label, align = 'end' }: {
  trigger: ReactNode; items: (MenuItem | 'separator')[]; label?: string; align?: 'start' | 'end';
}) {
  return (
    <Dropdown.Root>
      <Dropdown.Trigger asChild aria-label={label}>{trigger}</Dropdown.Trigger>
      <Dropdown.Portal>
        <Dropdown.Content align={align} sideOffset={6} className="z-50 min-w-44 glass-thick rounded-2xl p-1.5 text-sm">
          {items.map((it, i) => it === 'separator'
            ? <Dropdown.Separator key={`sep-${i}`} className="my-1 h-px bg-slate-900/5 dark:bg-white/10" />
            : (
              <Dropdown.Item key={it.label} disabled={it.disabled} onSelect={it.onSelect}
                className={cn('flex cursor-pointer items-center gap-2.5 rounded-xl px-3 py-2 outline-none data-[disabled]:cursor-not-allowed data-[disabled]:opacity-50 data-[highlighted]:bg-brand-200/60 dark:data-[highlighted]:bg-white/10',
                  it.danger ? 'text-red-600' : 'text-slate-700 dark:text-slate-200')}>
                <span className="flex h-4 w-4 items-center justify-center">{it.checked ? <Check className="h-4 w-4" /> : it.icon}</span>
                {it.label}
              </Dropdown.Item>
            ))}
        </Dropdown.Content>
      </Dropdown.Portal>
    </Dropdown.Root>
  );
}

/** In-page tabs that switch content without changing the URL. */
export function Tabs<V extends string>({ tabs, value, onChange, label, children }: {
  tabs: { value: V; label: string; count?: number }[]; value: V; onChange: (value: V) => void; label: string; children?: ReactNode;
}) {
  return (
    <div>
      <div role="tablist" aria-label={label} className="mb-4 flex gap-6 border-b border-slate-900/5 dark:border-white/10">
        {tabs.map((t) => {
          const on = t.value === value;
          return (
            <button key={t.value} type="button" role="tab" aria-selected={on} onClick={() => onChange(t.value)}
              className={cn('-mb-px flex items-center gap-2 border-b-2 pb-2.5 pt-1 text-sm transition-colors',
                on ? 'border-brand-600 text-slate-900 dark:border-brand-600 dark:text-slate-100' : 'border-transparent text-slate-500 hover:text-slate-800 dark:hover:text-slate-200')}>
              {t.label}
              {t.count !== undefined && <span className="rounded-full bg-slate-900/5 px-1.5 text-xs tabular-nums dark:bg-white/10">{t.count}</span>}
            </button>
          );
        })}
      </div>
      <div role="tabpanel">{children}</div>
    </div>
  );
}
