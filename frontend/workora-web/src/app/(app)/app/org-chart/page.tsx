'use client';

import { useSearchParams } from 'next/navigation';
import { Suspense, useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { isUuid } from '@workora/shared/lib/ids';
import { cn } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { DepartmentTree } from '@/features/org-chart/components/department-tree';
import { PeopleTree } from '@/features/org-chart/components/people-tree';
import { useOrgChart } from '@/features/org-chart/hooks/useOrgChart';
import { OrgChartMessages as Msg } from '@/features/org-chart/messages';

type Tab = 'people' | 'departments';
const tabLabels: Record<Tab, string> = { people: Msg.People, departments: Msg.Departments };

function OrgChartPage() {
  const params = useSearchParams();
  const focus = params.get('focus');
  const focusId = isUuid(focus) ? focus : null;
  const [tab, setTab] = useState<Tab>('people');
  const [allCompanies, setAllCompanies] = useState(false);
  const { data, error, isLoading, mutate } = useOrgChart(allCompanies);

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description} />
      {!allCompanies && <CompanyNote />}
      <div className="mb-4 flex flex-wrap items-center gap-4">
        <div role="tablist" className="inline-flex rounded-md border border-slate-200 p-0.5 dark:border-slate-800">
          {(['people', 'departments'] as const).map((t) => (
            <button key={t} type="button" role="tab" aria-selected={tab === t} onClick={() => setTab(t)}
              className={cn('rounded-full px-3 py-1.5 text-sm font-medium', tab === t ? 'bg-brand-600 text-white on-brand' : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800')}>
              {tabLabels[t]}
            </button>
          ))}
        </div>
        {data?.canSeeAllCompanies && (
          <Checkbox id="oc-all" label={Msg.AllCompanies} checked={allCompanies} onChange={(e) => setAllCompanies(e.target.checked)} />
        )}
      </div>
      <Card className="p-4">
        {error ? <ErrorState message={error.message} onRetry={() => mutate()} />
          : isLoading || !data ? <div className="space-y-2">{[0, 1, 2, 3, 4].map((i) => <Skeleton key={i} className="h-12 w-full" />)}</div>
          : tab === 'people'
            ? <PeopleTree key={`p-${data.allCompanies}`} chart={data} focusId={focusId} />
            : <DepartmentTree key={`d-${data.allCompanies}`} chart={data} />}
      </Card>
    </>
  );
}

export default function Page() {
  return (
    <RequireModule module={ModuleCodes.Employee}>
      <RequirePermission permission={Permissions.EmployeesView}>
        <Suspense fallback={<Skeleton className="h-64" />}><OrgChartPage /></Suspense>
      </RequirePermission>
    </RequireModule>
  );
}
