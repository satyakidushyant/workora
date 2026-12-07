'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { AskEncashmentModal, EncashmentActionModal } from '@/features/leave/components/encashment-dialogs';
import { LeaveTabs } from '@/features/leave/components/leave-tabs';
import { encashmentActions, encashmentState, formatDays } from '@/features/leave/format';
import { useLeaveEncashments } from '@/features/leave/hooks/useLeave';
import { LeaveMessages } from '@/features/leave/messages';
import { EncashmentStatus, type EncashmentAction, type EncashmentStatusCode, type LeaveEncashment } from '@/features/leave/types';
import { formatMoney } from '@/features/payroll/format';

const Msg = LeaveMessages.Encashment;

function Encashments() {
  const [status, setStatus] = useState('');
  const { data, error, isLoading, mutate } = useLeaveEncashments(status ? (Number(status) as EncashmentStatusCode) : undefined);
  const [asking, setAsking] = useState(false);
  const [target, setTarget] = useState<{ item: LeaveEncashment; action: EncashmentAction } | null>(null);

  const columns: Column<LeaveEncashment>[] = [
    ...(data?.canManage ? [{ key: 'emp', header: 'Employee', cell: (e: LeaveEncashment) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{e.employeeName}</span><span className="block text-xs text-slate-500">{e.employeeCode}</span></span>
    ) }] : []),
    { key: 'leave', header: 'Leave', cell: (e) => (
      <span><span className="text-slate-900 dark:text-slate-100">{formatDays(e.days)} of {e.leaveTypeName}</span><span className="block text-xs text-slate-500">{e.yearName || e.year} balance</span></span>
    ) },
    { key: 'asked', header: 'Asked', cell: (e) => (
      <span><span className="whitespace-nowrap">{formatDate(e.requestedAt)}</span>{e.reason && <span className="block max-w-xs truncate text-xs text-slate-500" title={e.reason}>{e.reason}</span>}</span>
    ) },
    { key: 'status', header: 'Status', cell: (e) => {
      const s = encashmentState(e);
      return (
        <div>
          <Badge tone={s.tone}>{s.label}</Badge>
          {e.paidAmount != null && <p className="mt-1 text-xs tabular-nums text-slate-500">{formatMoney(e.paidAmount)}</p>}
          {e.decisionNote && <p className="mt-1 max-w-48 truncate text-xs text-slate-500" title={e.decisionNote}>HR: {e.decisionNote}</p>}
        </div>
      );
    } },
    { key: 'actions', header: '', className: 'w-48 text-right', cell: (e) => (
      <div className="flex justify-end gap-1">
        {encashmentActions(e).map((a) => (
          <Button key={a} size="sm" variant={a === 'approve' ? 'primary' : 'ghost'} onClick={() => setTarget({ item: e, action: a })}>{Msg.Actions[a].label}</Button>
        ))}
      </div>
    ) },
  ];

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description}
        actions={data?.canAsk ? <Button onClick={() => setAsking(true)}>{Msg.Ask}</Button> : undefined} />
      <LeaveTabs />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Select aria-label="Status" className="w-48" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">{Msg.All}</option>
            {Object.entries(EncashmentStatus).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </Select>
          {!!data?.waitingForMe && <Badge tone="warning">{Msg.WaitingForYou(data.waitingForMe)}</Badge>}
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(e) => String(e.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          empty={<EmptyState title={status ? Msg.NothingInState : Msg.Nothing} />}
        />
      </Card>
      <AskEncashmentModal open={asking} onOpenChange={setAsking} />
      <EncashmentActionModal target={target} onOpenChange={(v) => !v && setTarget(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.LeaveApply}><Encashments /></RequirePermission>;
}
