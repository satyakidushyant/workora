'use client';

import { useState } from 'react';
import { Card, CardBody, CardHeader, Stat } from '@workora/shared/components/ui/card';
import { Field, Select } from '@workora/shared/components/ui/input';
import { formatNumber } from '@workora/shared/lib/utils';
import { monthShort, percentLabel } from '../format';
import { useReport } from '../hooks/useReports';
import type { AttendanceGroup } from '../types';
import { BarList } from './bar-list';
import { FigureTable } from './figure-table';
import { useReports } from './report-context';
import { ReportFrame } from './report-frame';
import { ReportToolbar } from './report-toolbar';
import { YearSelect } from './year-select';

const rows = (items: AttendanceGroup[]) => items.map((g) => ({
  key: g.label, cells: [g.label, g.present, g.late, g.halfDay, g.absent, g.onLeave, percentLabel(g.rate), percentLabel(g.lateRate)],
}));
const headers = (first: string) => [first, 'Present', 'Late', 'Half day', 'Absent', 'On leave', 'Attendance', 'Late %'];

export function AttendanceReport() {
  const { allCompanies } = useReports();
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const q = { year, month, allCompanies };
  const { data, error, mutate } = useReport('attendance', q);
  return (
    <>
      <ReportToolbar kind="attendance" query={q}>
        <Field label="Month" htmlFor="rep-month">
          <Select id="rep-month" className="w-32" value={month} onChange={(e) => setMonth(Number(e.target.value))}>
            {Array.from({ length: 12 }, (_, i) => i + 1).map((m) => <option key={m} value={m}>{monthShort(m)}</option>)}
          </Select>
        </Field>
        <YearSelect value={year} onChange={setYear} />
      </ReportToolbar>
      <ReportFrame data={data} error={error} onRetry={() => mutate()}>
        {(r) => (
          <div className="space-y-6">
            <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
              <Stat label="Attendance" value={percentLabel(r.total.rate)} hint="Days attended over days to be worked; a half day counts half" />
              <Stat label="Late" value={percentLabel(r.total.lateRate)} hint={`${formatNumber(r.total.late)} late days`} />
              <Stat label="Absent" value={formatNumber(r.total.absent)} hint="days" />
              <Stat label="On leave" value={formatNumber(r.total.onLeave)} hint="days" />
            </div>
            <div className="grid gap-6 lg:grid-cols-2">
              <Card><CardHeader title="Attendance by department" /><CardBody>
                <BarList items={r.byDepartment.filter((g) => g.rate != null).map((g) => ({ label: g.label, value: g.rate!, display: percentLabel(g.rate) }))}
                  emptyText="No attendance recorded this month." />
              </CardBody></Card>
              <Card><CardHeader title="Absent days by department" /><CardBody>
                <BarList items={r.byDepartment.filter((g) => g.absent > 0).map((g) => ({ label: g.label, value: g.absent }))} emptyText="Nobody was absent." />
              </CardBody></Card>
            </div>
            {r.byCompany.length > 0 && (
              <Card><CardHeader title="By company" /><CardBody><FigureTable headers={headers('Company')} rows={rows(r.byCompany)} /></CardBody></Card>
            )}
            <Card><CardHeader title="Days by department" /><CardBody><FigureTable headers={headers('Department')} rows={rows(r.byDepartment)} /></CardBody></Card>
          </div>
        )}
      </ReportFrame>
    </>
  );
}
