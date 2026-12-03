'use client';

import { Plus } from 'lucide-react';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Modal } from '@workora/shared/components/ui/modal';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { formatHours } from '@/features/attendance/format';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { OvertimeDetails } from '@/features/overtime/components/overtime-details';
import { OvertimeStatusBadge } from '@/features/overtime/components/overtime-status';
import { RequestOvertimeModal } from '@/features/overtime/components/request-overtime-modal';
import { timeRange } from '@/features/overtime/format';
import { useMyOvertime, useRefreshOvertime } from '@/features/overtime/hooks/useOvertime';
import { overtimeService } from '@/features/overtime/services/overtime.service';
import type { OvertimeRequest } from '@/features/overtime/types';
import { formatMoney } from '@/features/payroll/format';
import { SelfServiceMessages } from '@/features/my/messages';

function MyOvertime() {
  const { data, error, isLoading, mutate } = useMyOvertime();
  const refresh = useRefreshOvertime();
  const [requesting, setRequesting] = useState(false);
  const [open, setOpen] = useState<OvertimeRequest | null>(null);
  const [cancelling, setCancelling] = useState(false);
  const list = data ?? [];
  const hours = (pred: (o: OvertimeRequest) => boolean) => list.filter(pred).reduce((t, o) => t + o.hours, 0);
  const paid = list.reduce((t, o) => t + (o.paidAmount ?? 0), 0);

  const cancel = async (o: OvertimeRequest) => {
    setCancelling(true);
    try {
      await overtimeService.cancel(o.id);
      toast.success(SelfServiceMessages.RequestCancelled);
      await refresh();
      setOpen(null);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setCancelling(false);
    }
  };

  const columns: Column<OvertimeRequest>[] = [
    { key: 'date', header: 'Date', cell: (o) => formatDate(o.overtimeDate) },
    { key: 'time', header: 'Time', cell: (o) => <span className="tabular-nums">{timeRange(o)}</span> },
    { key: 'hours', header: 'Hours', className: 'text-right', cell: (o) => <span className="tabular-nums">{formatHours(o.hours)}</span> },
    { key: 'reason', header: 'For', cell: (o) => <span className="line-clamp-1 max-w-xs">{o.reason}</span> },
    { key: 'status', header: 'Status', cell: (o) => <OvertimeStatusBadge status={o.status} /> },
  ];

  return (
    <>
      <PageHeader title="My overtime" description="Ask for overtime you worked or plan to work. Approved hours are paid with your salary."
        actions={<Button onClick={() => setRequesting(true)}><Plus className="h-4 w-4" aria-hidden /> Request overtime</Button>} />
      {list.length > 0 && (
        <div className="mb-6 grid gap-4 sm:grid-cols-3">
          <Stat label="Waiting for approval" value={formatHours(hours((o) => o.status === 1))} />
          <Stat label="Approved, to be paid" value={formatHours(hours((o) => o.status === 3 && !o.payrollRunId))} />
          <Stat label="Paid so far" value={formatMoney(paid)} />
        </div>
      )}
      <Card>
        <DataTable
          columns={columns}
          rows={data}
          rowKey={(o) => String(o.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={setOpen}
          empty={<EmptyState title="No overtime" description="Requests you make appear here." />}
        />
      </Card>
      <RequestOvertimeModal open={requesting} onOpenChange={setRequesting} />
      <Modal open={!!open} onOpenChange={(v) => !v && setOpen(null)} title="Overtime"
        description={open ? <OvertimeStatusBadge status={open.status} /> : undefined}
        footer={open?.canCancel ? <>
          <Button variant="secondary" onClick={() => setOpen(null)}>Close</Button>
          <Button variant="danger" onClick={() => open && cancel(open)} loading={cancelling}>Cancel request</Button>
        </> : undefined}>
        {open && <OvertimeDetails request={open} />}
      </Modal>
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Overtime}>
      <RequirePermission permission={Permissions.OvertimeSelf}>
        {linked ? <MyOvertime /> : <><PageHeader title="My overtime" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
