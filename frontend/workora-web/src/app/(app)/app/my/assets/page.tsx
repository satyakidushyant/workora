'use client';

import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatDate } from '@workora/shared/lib/utils';
import { useMyAssets } from '@/features/assets/hooks/useAssets';
import type { MyAsset } from '@/features/assets/types';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';

const asset: Column<MyAsset> = { key: 'asset', header: 'Asset', cell: (a) => (
  <span><span className="font-medium text-slate-900 dark:text-slate-100">{a.name}</span><span className="block text-xs text-slate-500">{a.assetTag}{a.serialNumber ? ` · S/N ${a.serialNumber}` : ''}</span></span>
) };
const category: Column<MyAsset> = { key: 'cat', header: 'Category', cell: (a) => a.category };

function MyAssets() {
  const { data, error, isLoading, mutate } = useMyAssets();
  const now = data?.filter((a) => !a.returnedDate);
  const past = data?.filter((a) => a.returnedDate);

  return (
    <>
      <PageHeader title="My assets" description="Company equipment handed to you. Ask HR if something here is wrong." />
      <Card>
        <CardHeader title="With you now" />
        <DataTable
          columns={[asset, category,
            { key: 'since', header: 'Since', cell: (a) => formatDate(a.assignedDate) },
            { key: 'note', header: 'Note', cell: (a) => <span className="line-clamp-1 max-w-xs">{a.notes ?? '—'}</span> }]}
          rows={now}
          rowKey={(a) => String(a.assignmentId)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          empty={<EmptyState title="No assets" description="Nothing has been handed to you." />}
        />
      </Card>
      {past && past.length > 0 && (
        <Card className="mt-6">
          <CardHeader title="Returned" />
          <DataTable
            columns={[asset, category,
              { key: 'from', header: 'Had it', cell: (a) => `${formatDate(a.assignedDate)} – ${formatDate(a.returnedDate)}` },
              { key: 'cond', header: 'Condition', cell: (a) => <span className="line-clamp-1 max-w-xs">{a.returnCondition ?? '—'}</span> }]}
            rows={past}
            rowKey={(a) => String(a.assignmentId)}
          />
        </Card>
      )}
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Assets}>
      <RequirePermission permission={Permissions.AssetsSelf}>
        {linked ? <MyAssets /> : <><PageHeader title="My assets" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
