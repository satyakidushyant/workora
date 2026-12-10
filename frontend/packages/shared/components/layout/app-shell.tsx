'use client';

import { Menu } from 'lucide-react';
import type { ReactNode } from 'react';
import { useUiStore } from '../../store/ui.store';
import type { NavGroup } from './nav-types';
import { RoleBadge } from './role-badge';
import { Sidebar } from './sidebar';
import { UserMenu } from './user-menu';

/**
 * Page frame used by both apps: sidebar, optional banners, top bar and content.
 * `contentKey` remounts the page when it changes (the tenant portal passes the active company).
 * `headerEnd` sits before the account menu (the tenant portal puts the notification bell there).
 */
export function AppShell({ navigation, homeLabel, banners, headerStart, headerEnd, contentKey, children }: {
  navigation: NavGroup[]; homeLabel: string; banners?: ReactNode; headerStart?: ReactNode; headerEnd?: ReactNode; contentKey?: string; children: ReactNode;
}) {
  const toggleSidebar = useUiStore((s) => s.toggleSidebar);
  return (
    <div className="min-h-screen bg-slate-50 dark:bg-slate-950">
      <Sidebar groups={navigation} homeLabel={homeLabel} />
      <div className="lg:pl-64">
        {banners}
        <header className="sticky top-0 z-20 flex h-16 items-center gap-3 border-b border-slate-200 bg-white/90 px-4 backdrop-blur dark:border-slate-800 dark:bg-slate-950/90 sm:px-6">
          <button onClick={toggleSidebar} className="rounded-md p-2 text-slate-500 hover:bg-slate-100 lg:hidden" aria-label="Open menu">
            <Menu className="h-5 w-5" />
          </button>
          {headerStart}
          <div className="ml-auto flex items-center gap-2">{headerEnd}<RoleBadge /><UserMenu /></div>
        </header>
        <main key={contentKey} className="mx-auto max-w-7xl px-4 py-6 sm:px-6 lg:py-8">{children}</main>
      </div>
    </div>
  );
}
