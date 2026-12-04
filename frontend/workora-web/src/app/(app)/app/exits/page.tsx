'use client';

import { DoorOpen, Plus } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { ExitModal } from '@/features/exits/components/exit-modal';
import { ExitStatusBadge } from '@/features/exits/components/exit-status';
import { StartExitModal } from '@/features/exits/components/start-exit-modal';
import { useExits } from '@/features/exits/hooks/useExits';
import { ExitMessages as Msg, ExitStatusLabels, ExitTypeLabels } from '@/features/exits/messages';
import type { EmployeeExit } from '@/features/exits/types';

export default function ExitsPage() {
  const [status, setStatus] = useState('');
  const [starting, setStarting] = useState(false);
  const [openId, setOpenId] = useState<number | null>(null);
  const { data, error, isLoading, mutate } = useExits(status ? Number(status) : null);
  const open = data?.items.find((x) => x.id === openId) ?? null;

  const columns: Column<EmployeeExit>[] = [
    { key: 'emp', header: 'Employee', cell: (x) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{x.employeeName}</span>
        <span className="block text-xs text-slate-500">{x.employeeCode}{x.departmentName ? ` · ${x.departmentName}` : ''}</span></span>
    ) },
    { key: 'type', header: 'Kind', cell: (x) => ExitTypeLabels[x.type] },
    { key: 'day', header: 'Last working day', cell: (x) => formatDate(x.lastWorkingDay) },
    { key: 'steps', header: 'Clearance', cell: (x) => (
      <span className="tabular-nums">{Msg.Steps(x.stepsDone, x.items.length)}
        {x.assetsOut.length > 0 && <span className="block text-xs text-amber-700 dark:text-amber-400">{x.assetsOut.length} asset(s) out</span>}</span>
    ) },
    { key: 'status', header: 'Status', cell: (x) => <ExitStatusBadge status={x.status} /> },
  ];

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description}
        actions={data?.canManage ? <Button onClick={() => setStarting(true)}><Plus className="h-4 w-4" aria-hidden /> {Msg.Start}</Button> : undefined} />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label={Msg.Status} htmlFor="ex-status">
            <Select id="ex-status" className="w-48" value={status} onChange={(e) => setStatus(e.target.value)}>
              <option value="">{Msg.All}</option>
              {Object.entries(ExitStatusLabels).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          {data && (data.submitted > 0 || data.inClearance > 0) && (
            <p className="ml-auto pb-2 text-sm text-slate-600 dark:text-slate-400">
              {Msg.WaitingForHr}: <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{data.submitted}</span>
              {' · '}{Msg.InClearance}: <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{data.inClearance}</span>
            </p>
          )}
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(x) => String(x.id)}
          loading={isLoading}
          error={error ? error.message || Msg.LoadFailed : null}
          onRetry={() => mutate()}
          onRowClick={(x) => setOpenId(x.id)}
          empty={<EmptyState icon={<DoorOpen className="h-6 w-6" aria-hidden />} title={Msg.Empty} description={Msg.EmptyHint} />}
        />
      </Card>
      {data?.canManage && <StartExitModal open={starting} onOpenChange={setStarting} />}
      <ExitModal exit={open} onOpenChange={(v) => !v && setOpenId(null)} />
    </>
  );
}
