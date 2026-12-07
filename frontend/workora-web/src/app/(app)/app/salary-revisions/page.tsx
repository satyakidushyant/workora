'use client';

import { Plus, TrendingUp } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { formatMoney } from '@/features/payroll/format';
import { ProposeRevisionModal } from '@/features/salary-revisions/components/propose-revision-modal';
import { RevisionModal } from '@/features/salary-revisions/components/revision-modal';
import { RevisionStatusBadge } from '@/features/salary-revisions/components/revision-status';
import { arrearsText, changeText } from '@/features/salary-revisions/format';
import { useSalaryRevisions } from '@/features/salary-revisions/hooks/useSalaryRevisions';
import { SalaryRevisionMessages as Msg, SalaryRevisionStatusLabels } from '@/features/salary-revisions/messages';
import type { SalaryRevision } from '@/features/salary-revisions/types';

export default function SalaryRevisionsPage() {
  const [status, setStatus] = useState('');
  const [proposing, setProposing] = useState(false);
  const [open, setOpen] = useState<SalaryRevision | null>(null);
  const { data, error, isLoading, mutate } = useSalaryRevisions(status ? Number(status) : null);

  const columns: Column<SalaryRevision>[] = [
    { key: 'emp', header: 'Employee', cell: (r) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{r.employeeName}</span>
        <span className="block text-xs text-slate-500">{r.employeeCode}{r.departmentName ? ` · ${r.departmentName}` : ''}</span></span>
    ) },
    { key: 'salary', header: 'Monthly basic', cell: (r) => (
      <span className="tabular-nums">₹{formatMoney(r.currentSalary)} → <span className="font-medium text-slate-900 dark:text-slate-100">₹{formatMoney(r.newSalary)}</span>
        <span className="block text-xs text-slate-500">{changeText(r)}</span></span>
    ) },
    { key: 'from', header: 'From', cell: (r) => formatDate(r.effectiveFrom) },
    { key: 'by', header: 'Proposed by', cell: (r) => r.proposedByName },
    { key: 'status', header: 'Status', cell: (r) => (
      <div>
        <RevisionStatusBadge status={r.status} />
        {arrearsText(r) && <p className="mt-1 text-xs tabular-nums text-slate-500">{arrearsText(r)}</p>}
      </div>
    ) },
  ];

  return (
    <>
      <PageHeader title={Msg.Title} description={data?.canSeeAll ? Msg.DescriptionAll : Msg.DescriptionTeam}
        actions={<Button onClick={() => setProposing(true)}><Plus className="h-4 w-4" aria-hidden /> {Msg.Propose}</Button>} />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label={Msg.Status} htmlFor="sr-status">
            <Select id="sr-status" className="w-48" value={status} onChange={(e) => setStatus(e.target.value)}>
              <option value="">{Msg.All}</option>
              {Object.entries(SalaryRevisionStatusLabels).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          {data && (data.waitingForHr > 0 || data.waitingForFinance > 0) && (
            <p className="ml-auto pb-2 text-sm text-slate-600 dark:text-slate-400">
              {Msg.WaitingForHr}: <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{data.waitingForHr}</span>
              {' · '}{Msg.WaitingForFinance}: <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{data.waitingForFinance}</span>
            </p>
          )}
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(r) => String(r.id)}
          loading={isLoading}
          error={error ? error.message || Msg.LoadFailed : null}
          onRetry={() => mutate()}
          onRowClick={setOpen}
          empty={<EmptyState icon={<TrendingUp className="h-6 w-6" aria-hidden />} title={Msg.Empty} description={Msg.EmptyHint} />}
        />
      </Card>
      <ProposeRevisionModal open={proposing} onOpenChange={setProposing} />
      <RevisionModal revision={open} onOpenChange={(v) => !v && setOpen(null)} />
    </>
  );
}
