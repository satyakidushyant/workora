'use client';

import { Download } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { Alert, EmptyState, ErrorState } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { formatHours } from '@/features/attendance/format';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { previousMonth, saveFile } from '@/features/compliance/format';
import { OvertimeRegisterLines } from '@/features/overtime/components/overtime-register-lines';
import { useOvertimeRegister } from '@/features/overtime/hooks/useOvertime';
import { OvertimeMessages } from '@/features/overtime/messages';
import { overtimeService as svc } from '@/features/overtime/services/overtime.service';
import type { OvertimeRegisterRow } from '@/features/overtime/types';
import { formatMoney } from '@/features/payroll/format';
import { currentMonth, monthRange } from '@/lib/dates';

function Register() {
  const [month, setMonth] = useState(() => previousMonth(currentMonth()));
  const { year, month: m } = monthRange(month);
  const { data: r, error, isLoading, mutate } = useOvertimeRegister(year, m);
  const [open, setOpen] = useState<OvertimeRegisterRow | null>(null);
  const [busy, setBusy] = useState(false);
  const period = new Date(year, m - 1, 1).toLocaleDateString('en-IN', { month: 'long', year: 'numeric' });

  const download = async () => {
    setBusy(true);
    try {
      saveFile(await svc.registerFile(year, m));
      toast.success(OvertimeMessages.RegisterDownloaded);
    } catch (e) {
      toast.error(OvertimeMessages.CouldNotDownloadRegister, ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  const columns: Column<OvertimeRegisterRow>[] = [
    { key: 'emp', header: 'Employee', cell: (x) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{x.employeeName}</span><span className="block text-xs text-slate-500">{x.employeeCode}</span></span>
    ) },
    { key: 'dept', header: 'Department', cell: (x) => x.departmentName ?? '—' },
    { key: 'count', header: 'Requests', className: 'text-right', cell: (x) => <span className="tabular-nums">{x.lines.length}</span> },
    { key: 'hours', header: 'Hours', className: 'text-right', cell: (x) => <span className="tabular-nums">{formatHours(x.hours)}</span> },
    { key: 'paid', header: 'Paid', className: 'text-right', cell: (x) => (
      <span className="tabular-nums">{formatMoney(x.paidAmount)}<span className="block text-xs text-slate-500">{formatHours(x.paidHours)}</span></span>
    ) },
    { key: 'await', header: 'Awaiting payroll', className: 'text-right', cell: (x) => (
      <span className="tabular-nums">{x.awaitingHours > 0 ? formatHours(x.awaitingHours) : '—'}</span>
    ) },
  ];

  return (
    <>
      <PageHeader title="Overtime register"
        description="Approved overtime worked in a month, by employee: what payroll paid and in which month, and what waits for the next payroll."
        actions={<Button variant="secondary" loading={busy} disabled={!r || r.rows.length === 0} onClick={download}><Download className="h-4 w-4" /> Download CSV</Button>} />
      <CompanyNote />
      <div className="mb-4 flex items-end gap-3">
        <Field label="Month worked" htmlFor="otr-month">
          <Input id="otr-month" type="month" className="w-44" value={month} max={currentMonth()} onChange={(e) => e.target.value && setMonth(e.target.value)} />
        </Field>
      </div>
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : (
        <div className="space-y-4">
          {r && r.pendingRequests > 0 && (
            <Alert tone="info" title={`${r.pendingRequests} request${r.pendingRequests === 1 ? '' : 's'} for ${period} still waiting for approval`}
              action={<Link href="/app/overtime" className="font-medium underline">Review overtime</Link>}>
              Only approved overtime is in the register.
            </Alert>
          )}
          {r && r.rows.length > 0 && (
            <div className="grid gap-4 sm:grid-cols-3">
              <Stat label="Approved hours" value={formatHours(r.approvedHours)} hint={`${r.rows.length} employee${r.rows.length === 1 ? '' : 's'}`} />
              <Stat label="Paid by payroll" value={formatMoney(r.paidAmount)} hint={`${formatHours(r.paidHours)} at twice the hourly rate`} />
              <Stat label="Awaiting payroll" value={formatHours(r.awaitingHours)} hint="Paid with the next payroll run" />
            </div>
          )}
          <Card>
            <DataTable
              columns={columns}
              rows={r?.rows}
              rowKey={(x) => String(x.employeeId)}
              loading={isLoading}
              onRowClick={setOpen}
              empty={<EmptyState title={`No approved overtime in ${period}`} />}
            />
          </Card>
        </div>
      )}
      <OvertimeRegisterLines row={open} period={period} onOpenChange={(v) => !v && setOpen(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PayrollView}><Register /></RequirePermission>;
}
