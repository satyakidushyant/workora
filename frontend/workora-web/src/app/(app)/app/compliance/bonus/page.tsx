'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState, ErrorState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { ComplianceTabs } from '@/features/compliance/components/compliance-tabs';
import { bonusRate, financialYearLabel, financialYearOf, financialYearOptions } from '@/features/compliance/format';
import { useBonusReport } from '@/features/compliance/hooks/useCompliance';
import { ComplianceMessages } from '@/features/compliance/messages';
import type { BonusRow } from '@/features/compliance/types';
import { formatMoney } from '@/features/payroll/format';
import { localToday } from '@/lib/dates';

function Bonus() {
  const current = financialYearOf(localToday());
  const [year, setYear] = useState(current);
  const [rateText, setRateText] = useState('8.33');
  const rate = bonusRate(rateText);
  const { data: r, error, isLoading, mutate } = useBonusReport(year, rate);

  const columns: Column<BonusRow>[] = [
    { key: 'emp', header: 'Employee', cell: (x) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{x.employeeName}</span><span className="block text-xs text-slate-500">{x.employeeCode}</span></span>
    ) },
    { key: 'months', header: 'Months counted', className: 'text-right', cell: (x) => <span className="tabular-nums">{x.months}</span> },
    { key: 'wages', header: 'Bonus wages', className: 'text-right', cell: (x) => <span className="tabular-nums">{formatMoney(x.bonusWages)}</span> },
    { key: 'bonus', header: 'Bonus', className: 'text-right', cell: (x) => <span className="tabular-nums font-medium">{formatMoney(x.bonus)}</span> },
  ];

  return (
    <>
      <PageHeader title="Compliance" description="Statutory bonus from the year's approved payroll: months with basic up to 21,000 count, on basic up to 7,000 a month." />
      <ComplianceTabs />
      <div className="mb-4 flex flex-wrap items-end gap-3">
        <Field label="Financial year" htmlFor="bn-year">
          <Select id="bn-year" className="w-36" value={year} onChange={(e) => setYear(Number(e.target.value))}>
            {financialYearOptions(current).map((y) => <option key={y} value={y}>{financialYearLabel(y)}</option>)}
          </Select>
        </Field>
        <Field label="Rate (%)" htmlFor="bn-rate" error={rate == null ? ComplianceMessages.BonusRateRange : undefined}>
          <Input id="bn-rate" type="number" step="0.01" min={8.33} max={20} className="w-28" aria-invalid={rate == null}
            value={rateText} onChange={(e) => setRateText(e.target.value)} />
        </Field>
      </div>
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : (
        <div className="space-y-4">
          {r && r.rows.length > 0 && (
            <div className="grid gap-4 sm:grid-cols-3">
              <Stat label="Bonus" value={formatMoney(r.totalBonus)} hint={`${r.rows.length} employee${r.rows.length === 1 ? '' : 's'} at ${r.rate}%`} />
              <Stat label="Bonus wages" value={formatMoney(r.totalBonusWages)} hint={`${r.payrollMonths} approved payroll month${r.payrollMonths === 1 ? '' : 's'}`} />
              <Stat label="Not eligible" value={String(r.notEligible)} hint="Basic above 21,000 every month" />
            </div>
          )}
          <Card>
            <DataTable
              columns={columns}
              rows={rate == null ? [] : r?.rows}
              rowKey={(x) => String(x.employeeId)}
              loading={isLoading}
              empty={<EmptyState title={`No bonus for ${financialYearLabel(year)}`} description="Bonus comes from approved payroll runs in the year." />}
            />
          </Card>
        </div>
      )}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.ComplianceView}><Bonus /></RequirePermission>;
}
