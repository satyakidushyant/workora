'use client';

import { useState } from 'react';
import { Card, CardBody, CardHeader, Stat } from '@workora/shared/components/ui/card';
import { Field, Select } from '@workora/shared/components/ui/input';
import { formatMoney, periodLabel } from '@/features/payroll/format';
import { changeLabel, moneyShort, monthYearShort, percentLabel } from '../format';
import { useReport } from '../hooks/useReports';
import { BarList } from './bar-list';
import { ColumnChart } from './column-chart';
import { FigureTable } from './figure-table';
import { useReports } from './report-context';
import { ReportFrame } from './report-frame';
import { ReportToolbar } from './report-toolbar';

export function PayrollReport() {
  const { allCompanies } = useReports();
  const [months, setMonths] = useState(12);
  const q = { months, allCompanies };
  const { data, error, mutate } = useReport('payroll', q);
  return (
    <>
      <ReportToolbar kind="payroll" query={q}>
        <Field label="Period" htmlFor="rep-months">
          <Select id="rep-months" className="w-40" value={months} onChange={(e) => setMonths(Number(e.target.value))}>
            {[3, 6, 12, 24].map((m) => <option key={m} value={m}>Last {m} months</option>)}
          </Select>
        </Field>
      </ReportToolbar>
      <ReportFrame data={data} error={error} onRetry={() => mutate()}>
        {(r) => {
          const latest = r.periods.at(-1);
          return (
            <div className="space-y-6">
              <p className="text-sm text-slate-500">Only approved or paid payroll counts.</p>
              <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
                <Stat label="Gross" value={moneyShort(r.gross)} hint={`${r.periods.length} ${r.periods.length === 1 ? 'month' : 'months'} with payroll`} />
                <Stat label="Net paid" value={moneyShort(r.net)} />
                <Stat label="Latest month" value={latest ? moneyShort(latest.gross) : '—'}
                  hint={latest ? `${periodLabel(latest.month, latest.year)} · ${changeLabel(latest.change)} on the month before` : 'No approved payroll yet'} />
                <Stat label="Average gross" value={latest ? moneyShort(latest.averageGross) : '—'} hint={latest ? `${latest.employees} people paid` : undefined} />
              </div>
              <Card>
                <CardHeader title="Gross by month" />
                <CardBody className="grid gap-6 lg:grid-cols-[3fr_2fr]">
                  {r.periods.length === 0 ? <p className="text-sm text-slate-500">No approved payroll in this period.</p> : (
                    <ColumnChart label="Gross pay by month" columns={r.periods.map((p) => ({
                      key: `${p.year}-${p.month}`, label: monthYearShort(p.month, p.year), value: p.gross,
                      tooltip: `${periodLabel(p.month, p.year)}: gross ${formatMoney(p.gross)}, ${p.employees} paid`,
                    }))} />
                  )}
                  <FigureTable caption="Payroll by month" headers={['Month', 'Paid', 'Gross', 'Net', 'Change']}
                    rows={[...r.periods].reverse().map((p) => ({ key: `${p.year}-${p.month}`, cells: [monthYearShort(p.month, p.year), p.employees, formatMoney(p.gross), formatMoney(p.net), changeLabel(p.change)] }))} />
                </CardBody>
              </Card>
              <div className="grid gap-6 lg:grid-cols-2">
                <Card>
                  <CardHeader title="Gross by department" description={r.latestYear && r.latestMonth ? periodLabel(r.latestMonth, r.latestYear) : undefined} />
                  <CardBody>
                    <BarList items={r.byDepartment.map((g) => ({ label: g.label, value: g.gross, display: moneyShort(g.gross), hint: `${percentLabel(g.share)} of gross, ${g.employees} people` }))}
                      emptyText="No approved payroll yet." />
                  </CardBody>
                </Card>
                {r.byCompany.length > 0 && (
                  <Card><CardHeader title="By company" description="The whole period" /><CardBody>
                    <FigureTable headers={['Company', 'Gross', 'Net', 'Share']}
                      rows={r.byCompany.map((g) => ({ key: g.label, cells: [g.label, formatMoney(g.gross), formatMoney(g.net), percentLabel(g.share)] }))} />
                  </CardBody></Card>
                )}
              </div>
            </div>
          );
        }}
      </ReportFrame>
    </>
  );
}
