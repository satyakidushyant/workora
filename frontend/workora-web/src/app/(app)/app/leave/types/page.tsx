'use client';

import { CalendarPlus, Plus } from 'lucide-react';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { LeaveTabs } from '@/features/leave/components/leave-tabs';
import { LeaveTypeModal } from '@/features/leave/components/leave-type-modal';
import { accrualSummary, creditText, encashText, formatDays } from '@/features/leave/format';
import { useLeaveTypes, useRefreshLeave } from '@/features/leave/hooks/useLeave';
import { leaveService } from '@/features/leave/services/leave.service';
import type { LeaveType } from '@/features/leave/types';

function LeaveTypesPage() {
  const { data, error, isLoading, mutate } = useLeaveTypes();
  const canManage = useHasPermission(Permissions.LeaveManage);
  const [modal, setModal] = useState<{ open: boolean; editing: LeaveType | null }>({ open: false, editing: null });
  const edit = (t: LeaveType) => setModal({ open: true, editing: t });
  const refresh = useRefreshLeave();
  const [running, setRunning] = useState(false);
  const runAccrual = async () => {
    setRunning(true);
    try {
      toast.success(accrualSummary(await leaveService.runAccrual()));
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setRunning(false);
    }
  };

  const columns: Column<LeaveType>[] = [
    { key: 'code', header: 'Code', cell: (t) => <code className="text-xs">{t.code}</code> },
    {
      key: 'name',
      header: 'Leave type',
      cell: (t) => (
        <div className="min-w-0">
          <p className="font-medium text-slate-900 dark:text-slate-100">{t.name}</p>
          {t.description && <p className="truncate text-xs text-slate-500">{t.description}</p>}
        </div>
      ),
    },
    { key: 'quota', header: 'Per year', cell: (t) => <span className="tabular-nums">{formatDays(t.annualQuota)}</span> },
    { key: 'credit', header: 'Credit', cell: (t) => (
      <span>{creditText(t.accrualMethod, t.carryForwardLimit)}{encashText(t) && <span className="block text-xs text-slate-500">{encashText(t)}</span>}</span>
    ) },
    { key: 'approval', header: 'Approval', cell: (t) => (t.requiresHrApproval ? 'Manager, then HR' : 'Manager') },
    { key: 'negative', header: 'Beyond balance', cell: (t) => (t.allowNegativeBalance ? 'Allowed' : 'Not allowed') },
    { key: 'pay', header: 'Pay', cell: (t) => (t.isPaid ? 'Paid' : <Badge tone="warning">Loss of pay</Badge>) },
    { key: 'status', header: 'Status', cell: (t) => (t.isActive ? <Badge tone="success">In use</Badge> : <Badge>Not in use</Badge>) },
    { key: 'actions', header: '', className: 'w-24 text-right', cell: (t) => (canManage ? <Button size="sm" variant="ghost" onClick={() => edit(t)}>Edit</Button> : null) },
  ];

  return (
    <>
      <PageHeader
        title="Leave"
        description="The kinds of leave employees can take, and how many days they get each year."
        actions={canManage && (
          <>
            <Button variant="secondary" loading={running} onClick={runAccrual} title="Credits monthly leave and carries unused days into this year. This also runs on its own every day.">
              <CalendarPlus className="h-4 w-4" /> Credit leave now
            </Button>
            <Button onClick={() => setModal({ open: true, editing: null })}><Plus className="h-4 w-4" /> Add leave type</Button>
          </>
        )}
      />
      <LeaveTabs />
      <CompanyNote />
      <Card>
        <DataTable
          columns={columns}
          rows={data}
          rowKey={(t) => t.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={canManage ? edit : undefined}
          empty={<EmptyState title="No leave types yet" description={canManage ? 'Add types such as casual, sick and earned leave.' : undefined} />}
        />
      </Card>
      <LeaveTypeModal open={modal.open} onOpenChange={(open) => setModal((m) => ({ ...m, open }))} editing={modal.editing} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.LeaveView}><LeaveTypesPage /></RequirePermission>;
}
