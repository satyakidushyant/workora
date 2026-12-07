'use client';

import { useState, type ReactNode } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkTabs } from '@workora/shared/components/ui/link-tabs';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { ReportsProvider } from '@/features/reports/components/report-context';
import { useReportOptions } from '@/features/reports/hooks/useReports';

function ReportsShell({ children }: { children: ReactNode }) {
  const { data: options, error, mutate } = useReportOptions();
  const [allCompanies, setAllCompanies] = useState(false);

  const tabs = [
    { href: '/app/reports/headcount', label: 'Headcount' },
    { href: '/app/reports/attrition', label: 'Attrition' },
    { href: '/app/reports/leave', label: 'Leave' },
    { href: '/app/reports/attendance', label: 'Attendance' },
    ...(options?.canSeePayroll ? [{ href: '/app/reports/payroll', label: 'Payroll cost' }] : []),
    { href: '/app/reports/builder', label: 'Build your own' },
  ];
  const scope = options && (options.teamOnly ? 'Your direct reports' : allCompanies ? 'All your companies' : options.scopeLabel);

  return (
    <>
      <PageHeader title="Reports" description={scope ? `Covering: ${scope}` : 'Headcount, attrition, leave and attendance.'} />
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} />
        : !options ? <Skeleton className="h-64" />
        : (
          <ReportsProvider value={{ options, allCompanies: allCompanies && options.canSeeAllCompanies, setAllCompanies }}>
            <LinkTabs label="Reports" tabs={tabs} />
            {children}
          </ReportsProvider>
        )}
    </>
  );
}

export default function ReportsLayout({ children }: { children: ReactNode }) {
  return (
    <RequireModule module={ModuleCodes.Reports}>
      <RequirePermission permission={Permissions.ReportsView}><ReportsShell>{children}</ReportsShell></RequirePermission>
    </RequireModule>
  );
}
