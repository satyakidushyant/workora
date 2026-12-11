'use client';

import { Menu } from 'lucide-react';
import type { ReactNode } from 'react';
import { useUiStore } from '../../store/ui.store';
import type { NavGroup } from './nav-types';
import { RoleBadge } from './role-badge';
import { Sidebar } from './sidebar';
import { UserMenu } from './user-menu';

/** Round white button used in the header (menu, bell, account). */
export const roundButton =
  'relative flex h-10 w-10 shrink-0 items-center justify-center glass-thin rounded-full text-slate-700 transition hover:bg-white/80 dark:text-slate-200 dark:hover:bg-white/15';

/**
 * Page frame used by both apps: the floating sidebar (a drawer on narrow screens), optional banners, the header
 * and the content. `headerStart` sits at the left of the header (the tenant portal puts the organization and
 * company switcher there); `headerEnd` sits before the account menu (the portal puts the notification bell there).
 * `contentKey` remounts the page when it changes (the tenant portal passes the active company).
 */
export function AppShell({ navigation, homeLabel, banners, headerStart, headerEnd, contentKey, sessionsHref, children }: {
  navigation: NavGroup[]; homeLabel: string; banners?: ReactNode; headerStart?: ReactNode; headerEnd?: ReactNode; contentKey?: string;
  /** Page listing the user's signed-in devices, linked from the account menu. */
  sessionsHref?: string; children: ReactNode;
}) {
  const toggleSidebar = useUiStore((s) => s.toggleSidebar);
  return (
    <div className="min-h-screen">
      <Sidebar groups={navigation} homeLabel={homeLabel} />
      <div className="lg:pl-[17.5rem]">
        {/* Fixed, not sticky, so no wrapper's overflow can make it scroll away; the spacer keeps its room in the flow. */}
        <header className="fixed inset-x-0 top-0 z-20 px-3 pt-3 sm:px-5 lg:left-[17.5rem] lg:pl-2 lg:pr-5">
          <div className="flex h-16 items-center gap-3 glass rounded-full pl-3 pr-2 sm:pl-5">
            <button onClick={toggleSidebar} className={`${roundButton} lg:hidden`} aria-label="Open menu">
              <Menu className="h-5 w-5" />
            </button>
            <div className="flex min-w-0 items-center gap-3">{headerStart ?? <span className="truncate text-sm text-slate-600 dark:text-slate-300">{homeLabel}</span>}</div>
            <div className="ml-auto flex items-center gap-2">{headerEnd}<RoleBadge /><UserMenu sessionsHref={sessionsHref} /></div>
          </div>
        </header>
        <div aria-hidden className="h-[4.75rem]" />
        {banners}
        <main key={contentKey} className="mx-auto max-w-[1400px] px-3 pb-5 pt-4 sm:px-5 lg:pl-2 lg:pr-5">
          {/* Every page sits on one glass panel, like the sidebar and header. */}
          <div className="glass min-h-[calc(100vh-7.5rem)] rounded-[2rem] px-4 py-6 sm:px-7 sm:py-8">{children}</div>
        </main>
      </div>
    </div>
  );
}
