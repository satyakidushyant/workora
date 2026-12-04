'use client';

import { Card, CardBody, CardHeader, Stat } from '@workora/shared/components/ui/card';
import { formatDate, formatNumber } from '@workora/shared/lib/utils';
import { monthYearShort } from '../format';
import { useReport } from '../hooks/useReports';
import type { CountItem } from '../types';
import { BarList } from './bar-list';
import { ColumnChart } from './column-chart';
import { FigureTable } from './figure-table';
import { useReports } from './report-context';
import { ReportFrame } from './report-frame';
import { ReportToolbar } from './report-toolbar';

const bars = (items: CountItem[]) => items.map((i) => ({ label: i.label, value: i.count }));

export function HeadcountReport() {
  const { allCompanies } = useReports();
  const q = { allCompanies };
  const { data, error, mutate } = useReport('headcount', q);
  return (
    <>
      <ReportToolbar kind="headcount" query={q} />
      <ReportFrame data={data} error={error} onRetry={() => mutate()}>
        {(r) => (
          <div className="space-y-6">
            <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
              <Stat label="Headcount" value={formatNumber(r.total)} hint={`${r.scope.label} · ${formatDate(r.asOf)}`} />
              <Stat label="Joined this month" value={formatNumber(r.joinedThisMonth)} />
              <Stat label="Left this month" value={formatNumber(r.leftThisMonth)} />
              <Stat label="Departments" value={formatNumber(r.byDepartment.length)} />
            </div>
            <Card>
              <CardHeader title="Last 12 months" description="People in place at the end of each month (today for this month)." />
              <CardBody className="grid gap-6 lg:grid-cols-[3fr_2fr]">
                <ColumnChart label="Headcount by month"
                  columns={r.trend.map((m) => ({
                    key: `${m.year}-${m.month}`, label: monthYearShort(m.month, m.year), value: m.headcount,
                    tooltip: `${monthYearShort(m.month, m.year)}: ${m.headcount} in place, ${m.joiners} joined, ${m.leavers} left`,
                  }))} />
                <FigureTable caption="Headcount by month" headers={['Month', 'Headcount', 'Joined', 'Left']}
                  rows={[...r.trend].reverse().slice(0, 6).map((m) => ({ key: `${m.year}-${m.month}`, cells: [monthYearShort(m.month, m.year), m.headcount, m.joiners, m.leavers] }))} />
              </CardBody>
            </Card>
            <div className="grid gap-6 lg:grid-cols-2">
              {r.byCompany.length > 0 && (
                <Card><CardHeader title="By company" /><CardBody><BarList items={bars(r.byCompany)} /></CardBody></Card>
              )}
              <Card><CardHeader title="By department" /><CardBody><BarList items={bars(r.byDepartment)} /></CardBody></Card>
              <Card><CardHeader title="By branch" /><CardBody><BarList items={bars(r.byBranch)} /></CardBody></Card>
              <Card><CardHeader title="By status" /><CardBody><BarList items={bars(r.byStatus)} /></CardBody></Card>
              <Card><CardHeader title="By gender" /><CardBody><BarList items={bars(r.byGender)} /></CardBody></Card>
              <Card><CardHeader title="By employment type" /><CardBody><BarList items={bars(r.byEmploymentType)} /></CardBody></Card>
            </div>
          </div>
        )}
      </ReportFrame>
    </>
  );
}
