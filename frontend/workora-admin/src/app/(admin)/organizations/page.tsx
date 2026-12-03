'use client';

import { Plus, Search } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Badge, statusTone } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Input, Select } from '@workora/shared/components/ui/input';
import { useOrganizations } from '@/features/platform/hooks/usePlatform';
import type { Organization } from '@/features/platform/types';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { formatDate, formatNumber } from '@workora/shared/lib/utils';

const columns: Column<Organization>[] = [
  {
    key: 'name',
    header: 'Organization',
    cell: (o) => (
      <div>
        <p className="font-medium text-slate-900 dark:text-slate-100">{o.name}</p>
        <p className="text-xs text-slate-500">{o.code}</p>
      </div>
    ),
  },
  { key: 'owner', header: 'Owner', cell: (o) => o.ownerEmail ?? '—' },
  { key: 'plan', header: 'Plan', cell: (o) => o.subscriptionPlan },
  { key: 'employees', header: 'Employees', cell: (o) => formatNumber(o.employeeCount), className: 'text-right tabular-nums' },
  { key: 'status', header: 'Status', cell: (o) => <Badge tone={statusTone(o.status)}>{o.status ?? (o.isActive ? 'Active' : 'Inactive')}</Badge> },
  { key: 'created', header: 'Created', cell: (o) => formatDate(o.createdAt) },
];

export default function OrganizationsPage() {
  const router = useRouter();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [active, setActive] = useState<'' | 'true' | 'false'>('');
  const searchTerm = useDebounce(search.trim());
  const query = { pageNumber: page, pageSize: 20, searchTerm: searchTerm || undefined, isActive: active === '' ? undefined : active === 'true' };
  const { data, error, isLoading, mutate } = useOrganizations(query);

  return (
    <>
      <PageHeader
        title="Organizations"
        description="Every tenant on the platform."
        actions={<Button asChild><Link href="/organizations/new"><Plus className="h-4 w-4" /> New organization</Link></Button>}
      />
      <Card>
        <div className="flex flex-wrap gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <div className="relative min-w-60 flex-1">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Search organizations" placeholder="Search by name or code" className="pl-9" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </div>
          <Select aria-label="Filter by status" className="w-40" value={active} onChange={(e) => { setActive(e.target.value as typeof active); setPage(1); }}>
            <option value="">All</option>
            <option value="true">Active</option>
            <option value="false">Inactive</option>
          </Select>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(o) => o.tenantUuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(o) => router.push(`/organizations/${o.tenantUuid}`)}
          empty={<EmptyState title={searchTerm ? 'No organizations match' : 'No organizations yet'} />}
        />
        {data && <Pagination page={page} pageSize={20} total={data.totalCount} onPage={setPage} />}
      </Card>
    </>
  );
}
