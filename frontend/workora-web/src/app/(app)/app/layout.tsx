'use client';

import type { ReactNode } from 'react';
import { RequireSession } from '@workora/shared/components/access/require-session';
import { AppShell } from '@workora/shared/components/layout/app-shell';
import { configureApi, signOut } from '@workora/shared/lib/axios';
import { navigate } from '@workora/shared/lib/navigation';
import { useSessionStore } from '@workora/shared/store/session.store';
import { SubscriptionBanner } from '@/components/layout/banners';
import { SupportBanner } from '@/features/support/components/support-banner';
import { CompanySwitcher } from '@/components/layout/company-switcher';
import { OrganizationName } from '@/components/layout/organization-name';
import { NotificationBell } from '@/features/notifications/components/notification-bell';
import { tenantNavigation } from '@/constants/navigation';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';

configureApi({
  onModuleNotLicensed: () => navigate('/app/not-licensed'),
  // An admin can still see the subscription and renew; everyone else is signed out.
  onTenantSuspended: (message) => {
    if (useSessionStore.getState().me?.roles.includes('TenantAdmin')) navigate('/app/billing-status');
    else void signOut(message);
  },
});

function TenantShell({ children }: { children: ReactNode }) {
  const tenantName = useSessionStore((s) => s.me?.tenant?.name ?? 'Organization');
  // Remount the page when the company changes so no component keeps data of the previous company.
  const companyKey = useActiveCompanyUuid();
  return (
    <AppShell navigation={tenantNavigation} homeLabel={tenantName} banners={<><SupportBanner /><SubscriptionBanner /></>} headerStart={<><OrganizationName /><CompanySwitcher /></>} headerEnd={<NotificationBell />} contentKey={companyKey} sessionsHref="/app/sessions">
      {children}
    </AppShell>
  );
}

export default function TenantLayout({ children }: { children: ReactNode }) {
  return (
    <RequireSession userType="tenant" wrongAppMessage="This is a Workora staff account. Sign in to the Workora admin panel instead.">
      <TenantShell>{children}</TenantShell>
    </RequireSession>
  );
}
