'use client';

import Link from 'next/link';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { formatDate } from '@workora/shared/lib/utils';
import { useAssets } from '../hooks/useAssets';

/** Assets an employee has now, on their profile. */
export function EmployeeAssetsCard({ employeeId, firstName }: { employeeId: number; firstName: string }) {
  const { data } = useAssets({ pageNumber: 1, pageSize: 50, employeeId });
  const items = data?.items;
  return (
    <Card>
      <CardHeader title="Assets" description={items ? `${items.length} with ${firstName}` : undefined} />
      <CardBody>
        {!items ? <Skeleton className="h-10" /> : items.length === 0 ? <p className="text-sm text-slate-500">{firstName} has no company assets.</p> : (
          <ul className="space-y-2 text-sm">
            {items.map((a) => (
              <li key={a.id} className="flex items-center justify-between gap-3">
                <Link href={`/app/assets/${a.id}`} className="font-medium text-brand-600 hover:underline">{a.assetTag} · {a.name}</Link>
                <span className="shrink-0 text-slate-500">since {formatDate(a.holder?.since)}</span>
              </li>
            ))}
          </ul>
        )}
      </CardBody>
    </Card>
  );
}
