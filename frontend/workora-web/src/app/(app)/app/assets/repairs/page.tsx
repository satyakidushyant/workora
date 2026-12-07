'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatDate } from '@workora/shared/lib/utils';
import { RepairStateBadge } from '@/features/assets/components/asset-status';
import { repairTook } from '@/features/assets/format';
import { useAssetRepairs } from '@/features/assets/hooks/useAssets';
import type { AssetRepairLogItem } from '@/features/assets/types';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { formatMoney } from '@/features/payroll/format';
import { localToday } from '@/lib/dates';

function RepairLog() {
  const router = useRouter();
  const thisYear = Number(localToday().slice(0, 4));
  const [openOnly, setOpenOnly] = useState(false);
  const [year, setYear] = useState(String(thisYear));
  const { data, error, isLoading, mutate } = useAssetRepairs({ openOnly: openOnly || undefined, year: !openOnly && year ? Number(year) : undefined });
  const today = localToday();

  const columns: Column<AssetRepairLogItem>[] = [
    { key: 'asset', header: 'Asset', cell: (x) => (
      <span><span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{x.assetTag}</span>
        <span className="block text-xs text-slate-500">{x.assetName} · {x.category}</span></span>
    ) },
    { key: 'issue', header: 'Issue', cell: (x) => (
      <span><span className="text-slate-900 dark:text-slate-100">{x.repair.issue}</span>
        {x.repair.returnNotes && <span className="block text-xs text-slate-500">Done: {x.repair.returnNotes}</span>}</span>
    ) },
    { key: 'vendor', header: 'Repaired by', cell: (x) => x.repair.vendor ?? <span className="text-slate-400">—</span> },
    { key: 'dates', header: 'Sent – back', cell: (x) => (
      <span><span className="tabular-nums">{formatDate(x.repair.sentDate)} – {x.repair.returnedDate ? formatDate(x.repair.returnedDate) : 'now'}</span>
        <span className="block text-xs text-slate-500">{repairTook(x.repair, today)}</span></span>
    ) },
    { key: 'cost', header: 'Cost', className: 'text-right', cell: (x) => x.repair.cost != null ? <span className="tabular-nums">{formatMoney(x.repair.cost)}</span> : <span className="text-slate-400">—</span> },
    { key: 'state', header: 'Status', cell: (x) => <RepairStateBadge repair={x.repair} /> },
  ];

  return (
    <>
      <Link href="/app/assets" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Assets</Link>
      <PageHeader title="Repair log" description="Every trip of an asset to repair or maintenance, what was wrong and what it cost." />
      <CompanyNote />
      <div className="mb-6 grid grid-cols-2 gap-3 sm:max-w-md">
        <div className="rounded-lg border border-slate-200 bg-white p-4 dark:border-slate-800 dark:bg-slate-900">
          <span className="block text-sm text-slate-500">In repair now</span>
          <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{data?.openCount ?? '—'}</span>
        </div>
        <div className="rounded-lg border border-slate-200 bg-white p-4 dark:border-slate-800 dark:bg-slate-900">
          <span className="block text-sm text-slate-500">Cost of listed repairs</span>
          <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{data ? formatMoney(data.totalCost) : '—'}</span>
        </div>
      </div>
      <Card>
        <div className="flex flex-wrap items-end gap-4 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Sent in" htmlFor="rl-year">
            <Select id="rl-year" className="w-36" value={year} disabled={openOnly} onChange={(e) => setYear(e.target.value)}>
              <option value="">All years</option>
              {Array.from({ length: 6 }, (_, i) => thisYear - i).map((y) => <option key={y} value={y}>{y}</option>)}
            </Select>
          </Field>
          <Checkbox id="rl-open" label="Only those in repair now" checked={openOnly} onChange={(e) => setOpenOnly(e.target.checked)} />
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(x) => String(x.repair.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(x) => router.push(`/app/assets/${x.assetId}`)}
          empty={<EmptyState title={openOnly ? 'Nothing in repair' : 'No repairs'} description={openOnly ? undefined : 'Repairs appear here once an asset is sent for repair.'} />}
        />
      </Card>
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.AssetsView}><RepairLog /></RequirePermission>;
}
