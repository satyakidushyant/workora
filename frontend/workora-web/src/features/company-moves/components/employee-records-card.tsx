'use client';

import Link from 'next/link';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { EmployeeStatusBadge } from '@/features/employees/components/employee-status';
import { recordPeriod } from '../format';
import { useEmployeeRecords } from '../hooks/useCompanyMoves';
import { CompanyMoveMessages as Msg } from '../messages';

/** The person's records in other companies of the organization; shown only when they have moved. */
export function EmployeeRecordsCard({ employeeId }: { employeeId: number }) {
  const { data } = useEmployeeRecords(employeeId, true);
  if (!data || data.length < 2) return null;

  return (
    <Card>
      <CardHeader title={Msg.RecordsTitle} description={Msg.RecordsDescription} />
      <CardBody>
        <ol className="space-y-3 text-sm">
          {data.map((r) => (
            <li key={r.employeeId} className="flex flex-wrap items-center justify-between gap-2">
              <span>
                {r.isThis
                  ? <span className="font-medium text-slate-900 dark:text-slate-100">{r.companyName}</span>
                  : <Link href={`/app/employees/${r.employeeId}`} className="font-medium text-brand-600 hover:underline">{r.companyName}</Link>}
                <span className="text-slate-500"> · {r.employeeCode} · {recordPeriod(r)}</span>
              </span>
              <span className="flex items-center gap-2">
                {r.isThis && <Badge tone="neutral">{Msg.ThisRecord}</Badge>}
                <EmployeeStatusBadge status={r.status as 1 | 2 | 3 | 4 | 5} />
              </span>
            </li>
          ))}
        </ol>
      </CardBody>
    </Card>
  );
}
