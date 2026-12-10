'use client';

import { ArrowLeft, ShieldAlert } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { use, useState } from 'react';
import useSWR from 'swr';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { Select } from '@workora/shared/components/ui/input';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { cn } from '@workora/shared/lib/utils';
import { SupportEntryModal } from '@/features/platform/components/organization-actions';
import { useOrganization } from '@/features/platform/hooks/usePlatform';
import { SupportTabBody, type SupportTab } from '@/features/support/components/support-tabs';
import { SupportViewMessages as M } from '@/features/support/messages';
import { supportService } from '@/features/support/services/support.service';
import { useSupportTargets } from '@/features/support/support-target.store';
import type { SupportCompany } from '@/features/support/types';
import { keys } from '@/lib/swr-keys';

/** Tabs whose lists belong to one company, so the company picker applies. */
const COMPANY_TABS: SupportTab[] = ['Employees', 'Departments', 'Designations', 'Branches', 'Leave', 'Payroll'];

const companyColumns: Column<SupportCompany>[] = [
  { key: 'name', header: 'Name', cell: (c) => <span className="font-medium">{c.name}</span> },
  { key: 'code', header: 'Code', cell: (c) => c.code },
  { key: 'currency', header: 'Currency', cell: (c) => c.currency },
  { key: 'status', header: 'Status', cell: (c) => <Badge tone={c.isActive ? 'success' : 'neutral'}>{c.isActive ? M.Active : M.Inactive}</Badge> },
];

export default function SupportViewPage({ params }: { params: Promise<{ uuid: string }> }) {
  const { uuid } = use(params);
  const router = useRouter();
  const { data: org } = useOrganization(uuid);
  const target = useSupportTargets((s) => s.targets[uuid]);
  const { setCompany, close } = useSupportTargets();
  const canWrite = useHasPermission('superadmin.tenant.write');
  const [tab, setTab] = useState<SupportTab>('Employees');
  const companies = useSWR(target ? keys.support.companies(uuid) : null, () => supportService.companies(target!));

  if (!target) {
    // Opened by URL or after the tab was closed: ask for the reason again.
    return org ? (
      <SupportEntryModal org={org} open onOpenChange={(open) => { if (!open) router.push(`/organizations/${uuid}`); }} />
    ) : (
      <Skeleton className="h-10 w-72" />
    );
  }

  const end = () => {
    close(uuid);
    router.push(`/organizations/${uuid}`);
  };

  return (
    <>
      <Link href={`/organizations/${uuid}`} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> {target.tenantName}</Link>
      <PageHeader
        title={`Support view: ${target.tenantName}`}
        description={target.allowChanges ? M.DescriptionChanges : M.DescriptionViewOnly}
        actions={<Button variant="secondary" onClick={end}>End support view</Button>}
      />

      <div className="mb-6 flex flex-wrap items-start gap-3 rounded-lg border border-amber-300 bg-amber-50 px-4 py-3 text-sm text-amber-900 dark:border-amber-700 dark:bg-amber-950 dark:text-amber-200">
        <ShieldAlert className="mt-0.5 h-4 w-4 shrink-0" aria-hidden />
        <Badge tone={target.allowChanges ? 'warning' : 'neutral'}>{target.allowChanges ? M.ChangesAllowed : M.ViewOnly}</Badge>
        <p className="min-w-0 flex-1"><strong>Reason:</strong> {target.reason}</p>
      </div>

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 dark:border-slate-800">
          <div role="tablist" className="flex flex-wrap gap-1">
            {M.Tabs.map((t) => (
              <button
                key={t}
                role="tab"
                aria-selected={tab === t}
                onClick={() => setTab(t)}
                className={cn('border-b-2 px-3 py-3 text-sm font-medium', tab === t ? 'border-brand-600 text-brand-700 dark:text-brand-300' : 'border-transparent text-slate-500 hover:text-slate-700')}
              >
                {t}
              </button>
            ))}
          </div>
          {COMPANY_TABS.includes(tab) && companies.data && companies.data.length > 1 && (
            <Select aria-label="Company" className="my-2 w-56" value={target.companyUuid ?? ''} onChange={(e) => setCompany(uuid, e.target.value)}>
              <option value="">Default company</option>
              {companies.data.map((c) => <option key={c.uuid} value={c.uuid}>{c.name}</option>)}
            </Select>
          )}
        </div>
        <SupportTabBody
          tab={tab}
          target={target}
          canWrite={canWrite}
          companies={<DataTable columns={companyColumns} rows={companies.data} rowKey={(c) => c.uuid} loading={companies.isLoading} error={companies.error?.message} onRetry={() => companies.mutate()} />}
        />
      </Card>
    </>
  );
}
