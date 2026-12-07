'use client';

import { Plus, Wrench } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { AssetFormModal } from '@/features/assets/components/asset-form-modal';
import { AssetStatusBadge } from '@/features/assets/components/asset-status';
import { useAssetCategories, useAssets } from '@/features/assets/hooks/useAssets';
import { AssetStatus, type Asset, type AssetStatusCode } from '@/features/assets/types';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';

const PAGE_SIZE = 20;

function Assets() {
  const router = useRouter();
  const canManage = useHasPermission(Permissions.AssetsManage);
  const [status, setStatus] = useState('');
  const [category, setCategory] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [adding, setAdding] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useAssets({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: status ? (Number(status) as AssetStatusCode) : undefined,
    category: category || undefined, searchTerm: searchTerm || undefined,
  });
  const { data: categories } = useAssetCategories();
  const counts = data?.counts;
  const tiles: { code: AssetStatusCode; value: number | undefined }[] = [
    { code: 1, value: counts?.available }, { code: 2, value: counts?.assigned }, { code: 3, value: counts?.inRepair }, { code: 4, value: counts?.retired },
  ];

  const columns: Column<Asset>[] = [
    { key: 'tag', header: 'Tag', cell: (a) => <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{a.assetTag}</span> },
    { key: 'name', header: 'Asset', cell: (a) => (
      <span><span className="text-slate-900 dark:text-slate-100">{a.name}</span>{a.serialNumber && <span className="block text-xs text-slate-500">S/N {a.serialNumber}</span>}</span>
    ) },
    { key: 'cat', header: 'Category', cell: (a) => a.category },
    { key: 'holder', header: 'With', cell: (a) => a.holder ? (
      <span><span className="text-slate-900 dark:text-slate-100">{a.holder.employeeName}</span><span className="block text-xs text-slate-500">since {formatDate(a.holder.since)}</span></span>
    ) : <span className="text-slate-400">—</span> },
    { key: 'status', header: 'Status', cell: (a) => <AssetStatusBadge status={a.status} /> },
  ];

  return (
    <>
      <PageHeader title="Assets" description="Company equipment, who has it, and its history."
        actions={<div className="flex flex-wrap gap-2">
          <Link href="/app/assets/repairs" className="inline-flex items-center gap-2 rounded-md border border-slate-300 bg-white px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 dark:border-slate-700 dark:bg-slate-900 dark:text-slate-200 dark:hover:bg-slate-800">
            <Wrench className="h-4 w-4" aria-hidden /> Repair log
          </Link>
          {canManage && <Button onClick={() => setAdding(true)}><Plus className="h-4 w-4" aria-hidden /> Add asset</Button>}
        </div>} />
      <CompanyNote />
      <div className="mb-6 grid grid-cols-2 gap-3 sm:grid-cols-4">
        {tiles.map((t) => {
          const active = status === String(t.code);
          return (
            <button key={t.code} type="button" aria-pressed={active}
              onClick={() => { setStatus(active ? '' : String(t.code)); setPage(1); }}
              className={cn('rounded-lg border bg-white p-4 text-left transition-colors dark:bg-slate-900',
                active ? 'border-brand-500 ring-1 ring-brand-500' : 'border-slate-200 hover:border-slate-300 dark:border-slate-800')}>
              <span className="block text-sm text-slate-500">{AssetStatus[t.code]}</span>
              <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{t.value ?? '—'}</span>
            </button>
          );
        })}
      </div>
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="as-status">
            <Select id="as-status" className="w-40" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(AssetStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Category" htmlFor="as-category">
            <Select id="as-category" className="w-44" value={category} onChange={(e) => { setCategory(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {(categories ?? []).map((c) => <option key={c} value={c}>{c}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="as-search">
            <Input id="as-search" className="w-64" placeholder="Tag, name, serial or employee" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(a) => String(a.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(a) => router.push(`/app/assets/${a.id}`)}
          empty={<EmptyState title="No assets" description={canManage && !status && !category && !searchTerm ? 'Add the first one to start tracking it.' : undefined} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <AssetFormModal open={adding} onOpenChange={setAdding} onSaved={(d) => router.push(`/app/assets/${d.asset.id}`)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.AssetsView}><Assets /></RequirePermission>;
}
