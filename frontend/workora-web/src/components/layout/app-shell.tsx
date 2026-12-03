'use client';

import { Menu } from 'lucide-react';
import type { ReactNode } from 'react';
import type { NavGroup } from '@/constants/navigation';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { useUiStore } from '@/store/ui.store';
import { SubscriptionBanner, SupportModeBanner } from './banners';
import { CompanySwitcher } from './company-switcher';
import { Sidebar } from './sidebar';
import { UserMenu } from './user-menu';

export function AppShell({ navigation, homeLabel, showCompanySwitcher, children }: {
  navigation: NavGroup[]; homeLabel: string; showCompanySwitcher?: boolean; children: ReactNode;
}) {
  const toggleSidebar = useUiStore((s) => s.toggleSidebar);
  // Remount the page when the company changes so no component keeps data of the previous company.
  const companyKey = useActiveCompanyUuid();

  return (
    <div className="min-h-screen bg-slate-50 dark:bg-slate-950">
      <Sidebar groups={navigation} homeLabel={homeLabel} />
      <div className="lg:pl-64">
        <SupportModeBanner />
        <SubscriptionBanner />
        <header className="sticky top-0 z-20 flex h-16 items-center gap-3 border-b border-slate-200 bg-white/90 px-4 backdrop-blur dark:border-slate-800 dark:bg-slate-950/90 sm:px-6">
          <button onClick={toggleSidebar} className="rounded-md p-2 text-slate-500 hover:bg-slate-100 lg:hidden" aria-label="Open menu">
            <Menu className="h-5 w-5" />
          </button>
          {showCompanySwitcher && <CompanySwitcher />}
          <div className="ml-auto"><UserMenu /></div>
        </header>
        <main key={companyKey} className="mx-auto max-w-7xl px-4 py-6 sm:px-6 lg:py-8">{children}</main>
      </div>
    </div>
  );
}
