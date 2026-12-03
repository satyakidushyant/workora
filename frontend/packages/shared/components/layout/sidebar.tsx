'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import type { NavGroup } from './nav-types';
import { cn } from '../../lib/utils';
import { useSessionStore } from '../../store/session.store';
import { useUiStore } from '../../store/ui.store';

export function Sidebar({ groups, homeLabel }: { groups: NavGroup[]; homeLabel: string }) {
  const pathname = usePathname();
  const me = useSessionStore((s) => s.me);
  const { sidebarOpen, setSidebar } = useUiStore();

  const visible = groups
    .map((g) => ({
      ...g,
      items: g.items.filter(
        (i) => (!i.module || me?.modules.includes(i.module)) && (!i.permission || me?.permissions.includes(i.permission)),
      ),
    }))
    .filter((g) => g.items.length > 0);

  return (
    <>
      {sidebarOpen && <div className="fixed inset-0 z-30 bg-slate-950/30 lg:hidden" onClick={() => setSidebar(false)} />}
      <aside
        className={cn(
          'fixed inset-y-0 left-0 z-40 flex w-64 flex-col border-r border-slate-200 bg-white transition-transform dark:border-slate-800 dark:bg-slate-950 lg:translate-x-0',
          sidebarOpen ? 'translate-x-0' : '-translate-x-full',
        )}
      >
        <div className="flex h-16 items-center gap-2 border-b border-slate-200 px-5 dark:border-slate-800">
          <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-brand-600 text-sm font-bold text-white">W</span>
          <div className="leading-tight">
            <p className="font-semibold text-slate-900 dark:text-slate-50">Workora</p>
            <p className="text-xs text-slate-500">{homeLabel}</p>
          </div>
        </div>
        <nav className="flex-1 overflow-y-auto px-3 py-4" aria-label="Main">
          {visible.map((group) => (
            <div key={group.title} className="mb-5">
              <p className="mb-1 px-2 text-xs font-medium text-slate-400">{group.title}</p>
              <ul className="space-y-0.5">
                {group.items.map((item) => {
                  const active = pathname === item.href || pathname.startsWith(`${item.href}/`);
                  const Icon = item.icon;
                  return (
                    <li key={item.href}>
                      {item.comingSoon ? (
                        <span className="flex items-center gap-3 rounded-lg px-2 py-2 text-sm text-slate-400" aria-disabled="true">
                          <Icon className="h-4 w-4" />
                          {item.label}
                          <span className="ml-auto text-[10px] text-slate-400">Soon<span className="sr-only"> (not available yet)</span></span>
                        </span>
                      ) : (
                        <Link
                          href={item.href}
                          onClick={() => setSidebar(false)}
                          aria-current={active ? 'page' : undefined}
                          className={cn(
                            'flex items-center gap-3 rounded-lg px-2 py-2 text-sm font-medium transition-colors',
                            active
                              ? 'bg-brand-50 text-brand-700 dark:bg-brand-950 dark:text-brand-300'
                              : 'text-slate-700 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-900',
                          )}
                        >
                          <Icon className="h-4 w-4" />
                          {item.label}
                        </Link>
                      )}
                    </li>
                  );
                })}
              </ul>
            </div>
          ))}
        </nav>
      </aside>
    </>
  );
}
