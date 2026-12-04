'use client';

import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, CardBody, CardHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { formatDate, formatNumber } from '@workora/shared/lib/utils';
import { monthShort, percentLabel } from '../format';
import { useReport } from '../hooks/useReports';
import type { AttritionGroup, Leaver } from '../types';
import { BarList } from './bar-list';
import { ColumnChart } from './column-chart';
import { FigureTable } from './figure-table';
import { useReports } from './report-context';
import { ReportFrame } from './report-frame';
import { ReportToolbar } from './report-toolbar';
import { YearSelect } from './year-select';

const groupRows = (items: AttritionGroup[]) =>
  items.map((g) => ({ key: g.label, cells: [g.label, g.opening, g.closing, g.leavers, percentLabel(g.rate)] }));

const leaverColumns: Column<Leaver>[] = [
  { key: 'name', header: 'Employee', cell: (l) => <span><span className="font-medium text-slate-900 dark:text-slate-100">{l.name}</span><span className="block text-xs text-slate-500">{l.employeeCode} · {l.department}</span></span> },
  { key: 'exit', header: 'Left', cell: (l) => <span className="whitespace-nowrap text-sm">{formatDate(l.exitDate)}</span> },
  { key: 'kind', header: 'Exit', cell: (l) => <Badge tone={l.voluntary ? 'neutral' : 'warning'}>{l.voluntary ? 'Resigned' : 'Terminated'}</Badge> },
  { key: 'tenure', header: 'Tenure', cell: (l) => <span className="text-sm tabular-nums">{l.tenureMonths >= 12 ? `${Math.floor(l.tenureMonths / 12)} y ${l.tenureMonths % 12} m` : `${l.tenureMonths} m`}</span> },
  { key: 'reason', header: 'Reason', cell: (l) => <span className="text-sm text-slate-600 dark:text-slate-300">{l.reason ?? '—'}</span> },
];

export function AttritionReport() {
  const { allCompanies } = useReports();
  const [year, setYear] = useState(new Date().getFullYear());
  const q = { year, allCompanies };
  const { data, error, isLoading, mutate } = useReport('attrition', q);
  return (
    <>
      <ReportToolbar kind="attrition" query={q}><YearSelect value={year} onChange={setYear} /></ReportToolbar>
      <ReportFrame data={data} error={error} onRetry={() => mutate()}>
        {(r) => (
          <div className="space-y-6">
            <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
              <Stat label="Attrition" value={percentLabel(r.rate)} hint={`Leavers over average headcount of ${formatNumber(r.averageHeadcount)}`} />
              <Stat label="Leavers" value={formatNumber(r.leavers)} hint={`${r.voluntary} resigned · ${r.involuntary} terminated`} />
              <Stat label="Joiners" value={formatNumber(r.joiners)} />
              <Stat label="Headcount" value={`${formatNumber(r.opening)} → ${formatNumber(r.closing)}`} hint={`Start of ${r.year} to ${r.year === new Date().getFullYear() ? 'today' : 'year end'}`} />
            </div>
            <Card>
              <CardHeader title="Leavers by month" />
              <CardBody>
                {r.months.length === 0 ? <p className="text-sm text-slate-500">This year has not started.</p> : (
                  <div className="grid gap-6 lg:grid-cols-[3fr_2fr]">
                    <ColumnChart label="Leavers by month" columns={r.months.map((m) => ({
                      key: String(m.month), label: monthShort(m.month), value: m.leavers,
                      tooltip: `${monthShort(m.month)}: ${m.leavers} left, ${m.joiners} joined, attrition ${percentLabel(m.rate)}`,
                    }))} />
                    <FigureTable caption="Attrition by month" headers={['Month', 'Joined', 'Left', 'End', 'Attrition']}
                      rows={r.months.map((m) => ({ key: String(m.month), cells: [monthShort(m.month), m.joiners, m.leavers, m.closing, percentLabel(m.rate)] }))} />
                  </div>
                )}
              </CardBody>
            </Card>
            <div className="grid gap-6 lg:grid-cols-2">
              {r.byCompany.length > 0 && (
                <Card><CardHeader title="By company" /><CardBody>
                  <FigureTable headers={['Company', 'Start', 'End', 'Left', 'Attrition']} rows={groupRows(r.byCompany)} />
                </CardBody></Card>
              )}
              <Card><CardHeader title="Leavers by department" /><CardBody>
                <BarList items={r.byDepartment.filter((g) => g.leavers > 0).map((g) => ({ label: g.label, value: g.leavers, hint: `attrition ${percentLabel(g.rate)}` }))}
                  emptyText="Nobody left." />
              </CardBody></Card>
              <Card><CardHeader title="By department" /><CardBody>
                <FigureTable headers={['Department', 'Start', 'End', 'Left', 'Attrition']} rows={groupRows(r.byDepartment)} />
              </CardBody></Card>
            </div>
            <Card>
              <CardHeader title="Who left" description={`${r.leaverList.length} in ${r.year}`} />
              <DataTable columns={leaverColumns} rows={r.leaverList} rowKey={(l) => String(l.employeeId)} loading={isLoading}
                empty={<p className="p-6 text-sm text-slate-500">Nobody left in {r.year}.</p>} />
            </Card>
          </div>
        )}
      </ReportFrame>
    </>
  );
}
