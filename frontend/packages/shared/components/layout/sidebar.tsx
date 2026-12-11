'use client';

import Link from 'next/link';
import { ChevronDown, X } from 'lucide-react';
import { useState } from 'react';
import { cn } from '../../lib/utils';
import { useUiStore } from '../../store/ui.store';
import type { NavGroup, NavItem } from './nav-types';
import { useIsActive, useVisibleNav } from './use-visible-nav';

function NavLink({ item, active, onNavigate }: { item: NavItem; active: boolean; onNavigate: () => void }) {
  const Icon = item.icon;
  if (item.comingSoon) {
    return (
      <span className="flex items-center gap-3 rounded-full px-2 py-1.5 text-sm text-slate-400" aria-disabled="true">
        <span className="flex h-7 w-7 items-center justify-center"><Icon className="h-4 w-4" aria-hidden /></span>
        {item.label}
        <span className="ml-auto pr-2 text-[10px]">Soon<span className="sr-only"> (not available yet)</span></span>
      </span>
    );
  }
  return (
    <Link
      href={item.href}
      onClick={onNavigate}
      aria-current={active ? 'page' : undefined}
      className={cn(
        'group flex items-center gap-3 rounded-full px-1.5 py-1.5 text-sm transition-colors',
        active ? 'bg-brand-600 text-white on-brand shadow-sm' : 'text-slate-700 hover:bg-white/60 dark:text-slate-300 dark:hover:bg-white/10',
      )}
    >
      <span className={cn('flex h-7 w-7 shrink-0 items-center justify-center rounded-full transition-colors',
        active ? 'bg-brand-300 text-slate-900' : 'bg-white/60 ring-1 ring-white/80 group-hover:bg-brand-100 dark:bg-white/5 dark:ring-white/10')}>
        <Icon className="h-3.5 w-3.5" aria-hidden />
      </span>
      <span className="truncate">{item.label}</span>
    </Link>
  );
}

/**
 * The main menu: a floating panel on wide screens and a drawer on narrow ones. Groups fold; the group of the
 * open page starts open. With a single group (the admin panel) its items are listed without a heading.
 */
export function Sidebar({ groups, homeLabel }: { groups: NavGroup[]; homeLabel: string }) {
  const visible = useVisibleNav(groups);
  const isActive = useIsActive(visible.flatMap((g) => g.items));
  const { sidebarOpen, setSidebar } = useUiStore();
  const [openGroups, setOpenGroups] = useState<Record<string, boolean>>({});
  const close = () => setSidebar(false);
  const single = visible.length === 1;

  return (
    <>
      {sidebarOpen && <div className="fixed inset-0 z-30 bg-slate-950/30 backdrop-blur-sm lg:hidden" onClick={close} />}
      <aside
        className={cn(
          'fixed bottom-3 left-3 top-3 z-40 flex w-64 flex-col glass-thick rounded-[2rem] transition-transform lg:translate-x-0',
          sidebarOpen ? 'translate-x-0' : '-translate-x-[110%]',
        )}
      >
        <div className="flex items-center justify-between gap-2 px-4 pb-3 pt-5">
          <div className="min-w-0">
            <span className="inline-block rounded-full border border-slate-900/70 px-4 py-1 text-xl font-normal tracking-tight text-slate-900 dark:border-slate-200/60 dark:text-slate-50">Workora</span>
            <p className="mt-1.5 truncate px-1 text-xs text-slate-500" title={homeLabel}>{homeLabel}</p>
          </div>
          <button onClick={close} className="rounded-full p-2 text-slate-500 hover:bg-slate-900/5 lg:hidden" aria-label="Close menu">
            <X className="h-5 w-5" />
          </button>
        </div>
        <nav className="flex-1 overflow-y-auto px-3 pb-4" aria-label="Main">
          {visible.map((group) => {
            const holdsActive = group.items.some(isActive);
            const open = single || (openGroups[group.title] ?? (holdsActive || group.items.length <= 6));
            const id = `nav-${group.title.toLowerCase().replace(/\s+/g, '-')}`;
            return (
              <div key={group.title} className="mb-2">
                {!single && (
                  <button
                    type="button"
                    aria-expanded={open}
                    aria-controls={id}
                    onClick={() => setOpenGroups((g) => ({ ...g, [group.title]: !open }))}
                    className="flex w-full items-center justify-between rounded-full px-3 py-1.5 text-xs text-slate-500 hover:text-slate-800 dark:hover:text-slate-200"
                  >
                    {group.title}
                    <ChevronDown className={cn('h-3.5 w-3.5 transition-transform', !open && '-rotate-90')} aria-hidden />
                  </button>
                )}
                {open && (
                  <ul id={id} className="space-y-0.5">
                    {group.items.map((item) => (
                      <li key={item.href}><NavLink item={item} active={isActive(item)} onNavigate={close} /></li>
                    ))}
                  </ul>
                )}
              </div>
            );
          })}
        </nav>
      </aside>
    </>
  );
}
