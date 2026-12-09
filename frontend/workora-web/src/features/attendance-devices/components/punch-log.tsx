'use client';

import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { formatDate } from '@workora/shared/lib/utils';
import { when } from '@/features/audit/format';
import { useAttendanceDevices, useAttendancePunches } from '../hooks/useAttendanceDevices';
import { DeviceMessages as Msg, outcomeLabels } from '../messages';
import { PunchOutcomes, PunchSources, type AttendancePunch, type PunchOutcomeCode } from '../types';

const PAGE_SIZE = 25;

/** Every punch received for the company, newest first, and what became of it. */
export function PunchLog() {
  const { data: devices } = useAttendanceDevices();
  const [deviceId, setDeviceId] = useState('');
  const [outcome, setOutcome] = useState('');
  const [date, setDate] = useState('');
  const [page, setPage] = useState(1);
  const { data, error, isLoading, mutate } = useAttendancePunches({
    deviceId: deviceId ? Number(deviceId) : undefined,
    outcome: outcome ? (Number(outcome) as PunchOutcomeCode) : undefined,
    date: date || undefined,
    pageNumber: page,
    pageSize: PAGE_SIZE,
  });
  const reset = (set: (v: string) => void) => (v: string) => { set(v); setPage(1); };

  const columns: Column<AttendancePunch>[] = [
    { key: 'at', header: Msg.PunchedAt, cell: (p) => <span className="whitespace-nowrap text-sm tabular-nums">{when(p.punchedAt)}</span> },
    { key: 'employee', header: Msg.Employee, cell: (p) => (
      <span className="text-sm">{p.employeeName && <span className="block font-medium text-slate-900 dark:text-slate-100">{p.employeeName}</span>}
        <span className="text-slate-500">{p.employeeCode}</span></span>
    ) },
    { key: 'from', header: Msg.From, cell: (p) => <span className="text-sm">{p.deviceName ?? (p.source === PunchSources.Upload ? Msg.Uploaded : '—')}</span> },
    { key: 'outcome', header: Msg.Outcome, cell: (p) => (
      <Badge tone={p.outcome === PunchOutcomes.Applied ? 'success' : 'warning'}>{outcomeLabels[p.outcome] ?? p.outcome}</Badge>
    ) },
    { key: 'day', header: Msg.Day, cell: (p) => <span className="whitespace-nowrap text-sm">{p.attendanceDate ? formatDate(p.attendanceDate) : '—'}</span> },
  ];

  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label={Msg.From} htmlFor="pl-device">
          <Select id="pl-device" className="w-48" value={deviceId} onChange={(e) => reset(setDeviceId)(e.target.value)}>
            <option value="">{Msg.AnyDevice}</option>
            {devices?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </Field>
        <Field label={Msg.Outcome} htmlFor="pl-outcome">
          <Select id="pl-outcome" className="w-48" value={outcome} onChange={(e) => reset(setOutcome)(e.target.value)}>
            <option value="">{Msg.AnyOutcome}</option>
            {Object.values(PunchOutcomes).map((o) => <option key={o} value={o}>{outcomeLabels[o]}</option>)}
          </Select>
        </Field>
        <Field label={Msg.Date} htmlFor="pl-date">
          <Input id="pl-date" type="date" className="w-40" value={date} onChange={(e) => reset(setDate)(e.target.value)} />
        </Field>
        {data && <span className="ml-auto pb-2 text-sm text-slate-500">{Msg.Total(data.totalCount)}</span>}
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(p) => String(p.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        empty={<EmptyState title={Msg.NoPunches} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}
