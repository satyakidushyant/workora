'use client';

import { ArrowLeft, ShieldAlert } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { use, useState } from 'react';
import useSWR from 'swr';
import { Badge, statusTone } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { Input, Select } from '@workora/shared/components/ui/input';
import { supportLogColumns } from '@workora/shared/components/support/support-log-columns';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import type { SupportTarget } from '@workora/shared/lib/axios';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { SupportEntryModal } from '@/features/platform/components/organization-actions';
import { useOrganization } from '@/features/platform/hooks/usePlatform';
import { supportService } from '@/features/support/services/support.service';
import { useSupportTargets } from '@/features/support/support-target.store';
import type { SupportEmployee, SupportUser } from '@/features/support/types';
import { keys } from '@/lib/swr-keys';

const PAGE_SIZE = 20;
const EMPLOYMENT_STATUS: Record<number, string> = { 1: 'Active', 2: 'Probation', 3: 'On leave', 4: 'Resigned', 5: 'Terminated' };
const TABS = ['Employees', 'Users', 'Companies', 'Support log'] as const;
type Tab = (typeof TABS)[number];

const employeeColumns: Column<SupportEmployee>[] = [
  { key: 'code', header: 'Code', cell: (e) => e.employeeCode },
  { key: 'name', header: 'Name', cell: (e) => <span className="font-medium">{e.fullName}</span> },
  { key: 'dept', header: 'Department', cell: (e) => e.departmentName ?? '—' },
  { key: 'title', header: 'Designation', cell: (e) => e.designationTitle ?? '—' },
  { key: 'branch', header: 'Branch', cell: (e) => e.branchName ?? '—' },
  { key: 'hired', header: 'Hired', cell: (e) => formatDate(e.hireDate) },
  { key: 'status', header: 'Status', cell: (e) => { const s = EMPLOYMENT_STATUS[e.employmentStatus] ?? '—'; return <Badge tone={statusTone(s)}>{s}</Badge>; } },
];

const userColumns: Column<SupportUser>[] = [
  { key: 'name', header: 'Name', cell: (u) => <span className="font-medium">{u.fullName}</span> },
  { key: 'email', header: 'Email', cell: (u) => u.email },
  { key: 'company', header: 'Company', cell: (u) => u.companyName ?? '—' },
  { key: 'roles', header: 'Roles', cell: (u) => u.roles.join(', ') || '—' },
  { key: 'status', header: 'Status', cell: (u) => <Badge tone={u.isActive ? 'success' : 'neutral'}>{u.isActive ? 'Active' : 'Inactive'}</Badge> },
];

function EmployeesTab({ target }: { target: SupportTarget }) {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const searchTerm = useDebounce(search.trim(), 300) || undefined;
  const q = { pageNumber: page, pageSize: PAGE_SIZE, searchTerm };
  const { data, error, isLoading, mutate } = useSWR(keys.support.employees(target.tenantUuid, target.companyUuid ?? 'default', q), () => supportService.employees(target, q), { keepPreviousData: true });
  return (
    <>
      <div className="border-b border-slate-200 p-4 dark:border-slate-800">
        <Input placeholder="Search by name, code or email" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} className="max-w-sm" aria-label="Search employees" />
      </div>
      <DataTable columns={employeeColumns} rows={data?.items} rowKey={(e) => e.uuid} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </>
  );
}

function UsersTab({ target }: { target: SupportTarget }) {
  const [page, setPage] = useState(1);
  const q = { pageNumber: page, pageSize: PAGE_SIZE };
  const { data, error, isLoading, mutate } = useSWR(keys.support.users(target.tenantUuid, q), () => supportService.users(target, q), { keepPreviousData: true });
  return (
    <>
      <DataTable columns={userColumns} rows={data?.items} rowKey={(u) => u.uuid} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </>
  );
}

function LogTab({ target }: { target: SupportTarget }) {
  const [page, setPage] = useState(1);
  const { data, error, isLoading, mutate } = useSWR(keys.support.log(target.tenantUuid, page), () => supportService.log(target, page));
  return (
    <>
      <DataTable columns={supportLogColumns} rows={data?.items} rowKey={(l) => `${l.timestamp}-${l.action}`} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      {data && <Pagination page={page} pageSize={10} total={data.totalCount} onPage={setPage} />}
    </>
  );
}

export default function SupportViewPage({ params }: { params: Promise<{ uuid: string }> }) {
  const { uuid } = use(params);
  const router = useRouter();
  const { data: org } = useOrganization(uuid);
  const target = useSupportTargets((s) => s.targets[uuid]);
  const { setCompany, close } = useSupportTargets();
  const [tab, setTab] = useState<Tab>('Employees');
  const companies = useSWR(target ? keys.support.companies(uuid) : null, () => supportService.companies(target!));

  if (!target) {
    // Opened by URL or after the tab was closed: ask for the reason again.
    return org ? (
      <SupportEntryModal org={org} open onOpenChange={(open) => { if (!open) router.push(`/organizations/${uuid}`); }} />
    ) : (
      <Skeleton className="h-10 w-72" />
    );
  }

  const companyColumns: Column<NonNullable<typeof companies.data>[number]>[] = [
    { key: 'name', header: 'Name', cell: (c) => <span className="font-medium">{c.name}</span> },
    { key: 'code', header: 'Code', cell: (c) => c.code },
    { key: 'currency', header: 'Currency', cell: (c) => c.currency },
    { key: 'status', header: 'Status', cell: (c) => <Badge tone={c.isActive ? 'success' : 'neutral'}>{c.isActive ? 'Active' : 'Inactive'}</Badge> },
  ];

  const end = () => {
    close(uuid);
    router.push(`/organizations/${uuid}`);
  };

  return (
    <>
      <Link href={`/organizations/${uuid}`} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> {target.tenantName}</Link>
      <PageHeader title={`Support view: ${target.tenantName}`} description="Read-only. Every request is recorded in the organization's support access log." actions={<Button variant="secondary" onClick={end}>End support view</Button>} />

      <div className="mb-6 flex items-start gap-3 rounded-lg border border-amber-300 bg-amber-50 px-4 py-3 text-sm text-amber-900 dark:border-amber-700 dark:bg-amber-950 dark:text-amber-200">
        <ShieldAlert className="mt-0.5 h-4 w-4 shrink-0" />
        <p><strong>Reason:</strong> {target.reason}</p>
      </div>

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 dark:border-slate-800">
          <div role="tablist" className="flex gap-1">
            {TABS.map((t) => (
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
          {tab === 'Employees' && companies.data && companies.data.length > 1 && (
            <Select aria-label="Company" className="my-2 w-56" value={target.companyUuid ?? ''} onChange={(e) => setCompany(uuid, e.target.value)}>
              <option value="">Default company</option>
              {companies.data.map((c) => <option key={c.uuid} value={c.uuid}>{c.name}</option>)}
            </Select>
          )}
        </div>
        {tab === 'Employees' && <EmployeesTab target={target} />}
        {tab === 'Users' && <UsersTab target={target} />}
        {tab === 'Companies' && <DataTable columns={companyColumns} rows={companies.data} rowKey={(c) => c.uuid} loading={companies.isLoading} error={companies.error?.message} onRetry={() => companies.mutate()} />}
        {tab === 'Support log' && <LogTab target={target} />}
      </Card>
    </>
  );
}
