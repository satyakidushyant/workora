'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState, ErrorState } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatDate } from '@workora/shared/lib/utils';
import { ComplianceTabs } from '@/features/compliance/components/compliance-tabs';
import { serviceLabel } from '@/features/compliance/format';
import { useGratuityReport } from '@/features/compliance/hooks/useCompliance';
import type { GratuityRow } from '@/features/compliance/types';
import { formatMoney } from '@/features/payroll/format';
import { localToday } from '@/lib/dates';

function Gratuity() {
  const [asOf, setAsOf] = useState(localToday);
  const { data: r, error, isLoading, mutate } = useGratuityReport(asOf);

  const columns: Column<GratuityRow>[] = [
    { key: 'emp', header: 'Employee', cell: (x) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{x.employeeName}</span><span className="block text-xs text-slate-500">{x.employeeCode}</span></span>
    ) },
    { key: 'dept', header: 'Department', cell: (x) => x.departmentName ?? '—' },
    { key: 'hired', header: 'Joined', cell: (x) => formatDate(x.hireDate) },
    { key: 'service', header: 'Service', cell: (x) => (
      <span>{serviceLabel(x.serviceYears, x.serviceMonths)}<span className="block text-xs text-slate-500">counts {x.countedYears} yr{x.countedYears === 1 ? '' : 's'}</span></span>
    ) },
    { key: 'basic', header: 'Monthly basic', className: 'text-right', cell: (x) => (
      x.monthlyBasic == null ? <span className="text-xs text-amber-700 dark:text-amber-400">No salary</span> : <span className="tabular-nums">{formatMoney(x.monthlyBasic)}</span>
    ) },
    { key: 'amount', header: 'Gratuity', className: 'text-right', cell: (x) => <span className="tabular-nums">{formatMoney(x.amount)}</span> },
    { key: 'payable', header: '', cell: (x) => (x.payable ? <Badge tone="success">Payable</Badge> : <Badge tone="neutral">Under 5 yrs</Badge>) },
  ];

  return (
    <>
      <PageHeader title="Compliance" description="Gratuity earned by everyone in service on a date: 15 days' basic for each year, a part year over six months counting as one, up to 20,00,000." />
      <ComplianceTabs />
      <div className="mb-4 flex items-end gap-3">
        <Field label="As of" htmlFor="gr-asof">
          <Input id="gr-asof" type="date" className="w-44" value={asOf} onChange={(e) => e.target.value && setAsOf(e.target.value)} />
        </Field>
      </div>
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : (
        <div className="space-y-4">
          {r && r.rows.length > 0 && (
            <div className="grid gap-4 sm:grid-cols-3">
              <Stat label="Gratuity provision" value={formatMoney(r.totalProvision)} hint={`${r.rows.length} employee${r.rows.length === 1 ? '' : 's'} in service`} />
              <Stat label="Payable on leaving" value={String(r.payableCount)} hint="Five years or more completed" />
              <Stat label="Without a salary" value={String(r.withoutSalary)} hint="Shown with no amount" />
            </div>
          )}
          <Card>
            <DataTable
              columns={columns}
              rows={r?.rows}
              rowKey={(x) => String(x.employeeId)}
              loading={isLoading}
              empty={<EmptyState title="Nobody in service on this date" />}
            />
          </Card>
        </div>
      )}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.ComplianceView}><Gratuity /></RequirePermission>;
}
