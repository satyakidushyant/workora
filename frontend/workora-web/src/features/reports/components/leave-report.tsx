'use client';

import { useState } from 'react';
import { Card, CardBody, CardHeader, Stat } from '@workora/shared/components/ui/card';
import { formatNumber } from '@workora/shared/lib/utils';
import { monthShort, percentLabel } from '../format';
import { useReport } from '../hooks/useReports';
import type { LeaveGroup } from '../types';
import { BarList } from './bar-list';
import { ColumnChart } from './column-chart';
import { FigureTable } from './figure-table';
import { useReports } from './report-context';
import { ReportFrame } from './report-frame';
import { ReportToolbar } from './report-toolbar';
import { YearSelect } from './year-select';

const days = (n: number) => `${formatNumber(n)} ${n === 1 ? 'day' : 'days'}`;
const groupRows = (items: LeaveGroup[]) => items.map((g) => ({ key: g.label, cells: [g.label, formatNumber(g.taken), formatNumber(g.pending), g.employees] }));

export function LeaveReport() {
  const { allCompanies } = useReports();
  const [year, setYear] = useState(new Date().getFullYear());
  const q = { year, allCompanies };
  const { data, error, mutate } = useReport('leave', q);
  return (
    <>
      <ReportToolbar kind="leave" query={q}><YearSelect value={year} onChange={setYear} /></ReportToolbar>
      <ReportFrame data={data} error={error} onRetry={() => mutate()}>
        {(r) => (
          <div className="space-y-6">
            <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
              <Stat label="Used" value={percentLabel(r.rate)} hint="Approved days over days allocated to people in place" />
              <Stat label="Taken" value={days(r.taken)} hint={`${r.employees} ${r.employees === 1 ? 'person' : 'people'}`} />
              <Stat label="Waiting for approval" value={days(r.pending)} />
              <Stat label="Allocated" value={days(r.allocated)} />
            </div>
            <Card>
              <CardHeader title="By leave type" />
              <CardBody>
                <FigureTable headers={['Leave type', 'Allocated', 'Taken', 'Waiting', 'People', 'Used']}
                  rows={r.byType.map((t) => ({ key: t.leaveType, cells: [t.leaveType, formatNumber(t.allocated), formatNumber(t.taken), formatNumber(t.pending), t.employees, percentLabel(t.rate)] }))} />
              </CardBody>
            </Card>
            <Card>
              <CardHeader title="Days taken by month" description="By the month the leave starts." />
              <CardBody>
                <ColumnChart label="Leave days taken by month" columns={r.byMonth.map((m) => ({
                  key: String(m.month), label: monthShort(m.month), value: m.taken, tooltip: `${monthShort(m.month)}: ${days(m.taken)}`,
                }))} />
              </CardBody>
            </Card>
            <div className="grid gap-6 lg:grid-cols-2">
              {r.byCompany.length > 0 && (
                <Card><CardHeader title="By company" /><CardBody>
                  <FigureTable headers={['Company', 'Taken', 'Waiting', 'People']} rows={groupRows(r.byCompany)} />
                </CardBody></Card>
              )}
              <Card><CardHeader title="Days taken by department" /><CardBody>
                <BarList items={r.byDepartment.map((g) => ({ label: g.label, value: g.taken, hint: `${g.employees} people, ${formatNumber(g.pending)} waiting` }))}
                  emptyText="No leave yet." />
              </CardBody></Card>
            </div>
          </div>
        )}
      </ReportFrame>
    </>
  );
}
