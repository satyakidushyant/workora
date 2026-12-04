'use client';

import { Plus } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { AckProgress, PolicyStatusBadge } from '@/features/policies/components/badges';
import { PolicyModal } from '@/features/policies/components/policy-modal';
import { usePolicies } from '@/features/policies/hooks/usePolicies';
import { PolicyCategory, PolicyStatus, type PolicyCategoryCode, type PolicyListItem, type PolicyStatusCode } from '@/features/policies/types';

const PAGE_SIZE = 20;
/** '' is everything; 'mine' is waiting for my acknowledgment; else a status code. */
type View = '' | 'mine' | `${PolicyStatusCode}`;

function Policies() {
  const router = useRouter();
  const canManage = useHasPermission(Permissions.PoliciesManage);
  const [view, setView] = useState<View>('');
  const [category, setCategory] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [creating, setCreating] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = usePolicies({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: view && view !== 'mine' ? (Number(view) as PolicyStatusCode) : undefined,
    toAcknowledge: view === 'mine' || undefined,
    category: category ? (Number(category) as PolicyCategoryCode) : undefined,
    searchTerm: searchTerm || undefined,
  });
  const counts = data?.counts;
  const pick = (v: View) => { setView(v); setPage(1); };
  const tiles: { view: View; label: string; value: number | undefined }[] = canManage
    ? [
        { view: '2', label: 'Published', value: counts?.published },
        { view: '1', label: 'Drafts', value: counts?.drafts },
        { view: '3', label: 'Archived', value: counts?.archived },
        { view: 'mine', label: 'Waiting for you', value: counts?.toAcknowledge },
      ]
    : [{ view: 'mine', label: 'Waiting for your acknowledgment', value: counts?.toAcknowledge }];

  const columns: Column<PolicyListItem>[] = [
    { key: 'title', header: 'Policy', cell: (p) => (
      <span className="block max-w-xl"><span className="font-medium text-slate-900 dark:text-slate-100">{p.title}</span>
        <span className="block text-xs text-slate-500">{PolicyCategory[p.category]}{p.summary ? ` · ${p.summary}` : ''}</span></span>
    ) },
    { key: 'version', header: 'Version', cell: (p) => (p.currentVersion == null
      ? <span className="text-sm text-slate-400">Not published</span>
      : <span className="whitespace-nowrap text-sm">Version {p.currentVersion}<span className="block text-xs text-slate-500">Effective {formatDate(p.effectiveDate!)}</span>
        {p.hasDraft && <span className="block text-xs text-brand-600">New version in draft</span>}</span>) },
    canManage
      ? { key: 'acks', header: 'Acknowledged', cell: (p) => (p.audience != null && p.acknowledged != null
        ? <AckProgress acknowledged={p.acknowledged} audience={p.audience} />
        : <span className="text-sm text-slate-400">{p.requiresAcknowledgment ? '—' : 'Not asked'}</span>) }
      : { key: 'mine', header: 'You', cell: (p) => (p.needsMyAcknowledgment
        ? <Badge tone="warning">Please acknowledge</Badge>
        : p.myAcknowledgedAt ? <span className="text-sm text-slate-500">Acknowledged {formatDate(p.myAcknowledgedAt)}</span>
        : <span className="text-sm text-slate-400">For reading</span>) },
    ...(canManage ? [{ key: 'status', header: 'Status', cell: (p: PolicyListItem) => <PolicyStatusBadge status={p.status} /> }] : []),
  ];

  return (
    <>
      <PageHeader title="Policies"
        description={canManage ? 'Company policies with their versions, and who acknowledged the version in force.' : 'Your company’s policies. Some ask you to confirm you have read them.'}
        actions={canManage && <Button onClick={() => setCreating(true)}><Plus className="h-4 w-4" aria-hidden /> New policy</Button>} />
      <CompanyNote />
      <div className={cn('mb-6 grid gap-3', canManage ? 'grid-cols-2 lg:grid-cols-4' : 'grid-cols-1 sm:max-w-xs')}>
        {tiles.map((t) => {
          const active = view === t.view;
          return (
            <button key={t.label} type="button" aria-pressed={active} onClick={() => pick(active ? '' : t.view)}
              className={cn('rounded-lg border bg-white p-4 text-left transition-colors dark:bg-slate-900',
                active ? 'border-brand-500 ring-1 ring-brand-500' : 'border-slate-200 hover:border-slate-300 dark:border-slate-800')}>
              <span className="block text-sm text-slate-500">{t.label}</span>
              <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{t.value ?? '—'}</span>
            </button>
          );
        })}
      </div>
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Show" htmlFor="po-view">
            <Select id="po-view" className="w-52" value={view} onChange={(e) => pick(e.target.value as View)}>
              <option value="">{canManage ? 'All' : 'All policies'}</option>
              <option value="mine">Waiting for my acknowledgment</option>
              {canManage && Object.entries(PolicyStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Category" htmlFor="po-cat">
            <Select id="po-cat" className="w-48" value={category} onChange={(e) => { setCategory(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(PolicyCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="po-search">
            <Input id="po-search" className="w-64" placeholder="Title or summary" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(p) => String(p.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(p) => router.push(`/app/policies/${p.id}`)}
          empty={<EmptyState title={view === 'mine' ? 'Nothing waits for you' : 'No policies'}
            description={view === 'mine' ? 'You have acknowledged every policy that asks for it.' : canManage ? 'Create one to get started.' : 'Your company has not published any policies yet.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      {canManage && <PolicyModal policy={null} open={creating} onOpenChange={setCreating} />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PoliciesView}><Policies /></RequirePermission>;
}
