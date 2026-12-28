'use client';

import { ArrowLeft, Ban, CheckCircle2, Download, FileArchive, RefreshCw, Wallet } from 'lucide-react';
import Link from 'next/link';
import { use, useMemo, useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { Alert, EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Input } from '@workora/shared/components/ui/input';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { NoPanAlert } from '@/features/payroll/components/no-pan-alert';
import { PayrollStatusBadge } from '@/features/payroll/components/payroll-status';
import { PayslipModal } from '@/features/payroll/components/payslip-modal';
import { disbursementCsv, formatMoney, payDaysText, periodLabel } from '@/features/payroll/format';
import { usePayrollRun, useRefreshPayroll } from '@/features/payroll/hooks/usePayroll';
import { payrollService as svc } from '@/features/payroll/services/payroll.service';
import type { Payslip } from '@/features/payroll/types';
import { PayrollMessages } from '@/features/payroll/messages';
import { ApprovalCard } from '@/features/payroll-approvals/components/approval-card';
import { useRunApprovals } from '@/features/payroll-approvals/hooks/usePayrollApprovals';
import { levelAfterWaiting } from '@/features/payroll-approvals/levels';
import { PayrollApprovalMessages } from '@/features/payroll-approvals/messages';

type Action = 'approve' | 'disburse' | 'cancel' | null;
const money = (v: number) => <span className="tabular-nums">{formatMoney(v)}</span>;

function downloadCsv(name: string, csv: string) {
  const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
  const a = document.createElement('a');
  a.href = url;
  a.download = name;
  a.click();
  URL.revokeObjectURL(url);
}

function RunDetail({ id }: { id: string }) {
  const { data: run, error, isLoading, mutate } = usePayrollRun(id);
  const { data: approvals } = useRunApprovals(id);
  const refresh = useRefreshPayroll();
  const canProcess = useHasPermission(Permissions.PayrollProcess);
  const canApprove = useHasPermission(Permissions.PayrollApprove);
  const canDisburse = useHasPermission(Permissions.PayrollDisburse);
  const canManage = useHasPermission(Permissions.PayrollManage);
  const canExport = useHasPermission(Permissions.PayrollExport);
  const canOpenEmployees = useHasPermission(Permissions.EmployeesView);
  const [search, setSearch] = useState('');
  const [open, setOpen] = useState<Payslip | null>(null);
  const [action, setAction] = useState<Action>(null);
  const [busy, setBusy] = useState<'recalc' | 'export' | 'payslips' | null>(null);
  const [missing, setMissing] = useState<number | null>(null);

  const rows = useMemo(() => {
    const q = search.trim().toLowerCase();
    return (run?.payslips ?? [])
      .filter((p) => !q || p.employeeName.toLowerCase().includes(q) || p.employeeCode.toLowerCase().includes(q))
      .sort((a, b) => a.employeeCode.localeCompare(b.employeeCode));
  }, [run, search]);

  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !run) return <div className="space-y-4"><Skeleton className="h-10 w-72" /><Skeleton className="h-56" /></div>;

  const period = periodLabel(run.periodMonth, run.periodYear);
  const fail = (e: unknown) => { toast.error(ApiError.from(e).message); throw e; };

  const recalc = async () => {
    setBusy('recalc');
    try {
      const r = await svc.recalculate(run.id);
      setMissing(r.employeesWithoutSalary ?? 0);
      toast.success(PayrollMessages.PayrollCalculatedAgain);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const exportFile = async () => {
    setBusy('export');
    try {
      const file = await svc.disbursement(run.id);
      downloadCsv(`payroll-${run.periodYear}-${String(run.periodMonth).padStart(2, '0')}-bank.csv`, disbursementCsv(file));
      if (file.missingBankDetails > 0) {
        toast.error(PayrollMessages.SomeBankDetailsAreMissing, PayrollMessages.NoBankAccountOnFile(file.missingBankDetails, file.missingBankDetails === 1 ? 'person has' : 'people have'));
      }
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const downloadPayslips = async () => {
    setBusy('payslips');
    try {
      await svc.payslipsZip(run.id);
      toast.success(PayrollMessages.PayslipsDownloaded);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  // With approval levels, approving signs the level waiting; only the last signature approves the run.
  const waiting = approvals?.waiting ?? null;
  const after = approvals ? levelAfterWaiting(approvals.steps) : null;
  const noPan = run.taxedWithoutPan?.length ? PayrollMessages.NoPanApprove(run.taxedWithoutPan.length) : '';
  const confirm = {
    approve: waiting && after ? {
      title: PayrollApprovalMessages.SignTitle(waiting, period), label: PayrollApprovalMessages.ApproveAs(waiting),
      description: PayrollApprovalMessages.SignDescription(after) + noPan,
      run: () => svc.approve(run.id).then(() => toast.success(PayrollApprovalMessages.SignedToast(waiting))),
    } : {
      title: `Approve payroll for ${period}?`, label: waiting ? PayrollApprovalMessages.ApproveAs(waiting) : 'Approve',
      description: 'Employees can see their payslips once payroll is approved. To change anything afterwards, cancel the run and calculate it again.' + noPan,
      run: () => svc.approve(run.id).then(() => toast.success(PayrollMessages.PayrollApproved)),
    },
    disburse: {
      title: `Mark payroll for ${period} as paid?`, label: 'Mark as paid',
      description: `Records that ${formatMoney(run.totalNetPay)} has been paid to ${run.payslips.length} ${run.payslips.length === 1 ? 'person' : 'people'}. This cannot be undone.`,
      run: () => svc.disburse(run.id).then(() => toast.success(PayrollMessages.PayrollMarkedAsPaid)),
    },
    cancel: {
      title: `Cancel payroll for ${period}?`, label: 'Cancel run', danger: true,
      description: 'Employees stop seeing these payslips. You can run the month again afterwards.',
      run: () => svc.cancel(run.id).then(() => toast.success(PayrollMessages.PayrollCancelled)),
    },
  } as const;
  const current = action ? confirm[action] : null;

  const columns: Column<Payslip>[] = [
    {
      key: 'employee', header: 'Employee',
      cell: (p) => <div className="min-w-0"><p className="truncate font-medium text-slate-900 dark:text-slate-100">{p.employeeName}</p><p className="text-xs text-slate-500">{p.employeeCode}</p></div>,
    },
    {
      key: 'days', header: 'Paid days', className: 'text-right',
      cell: (p) => (p.paidDays == null ? '—' : <span title={payDaysText(p.paidDays, p.lopDays) ?? undefined} className={p.lopDays ? 'text-amber-700 dark:text-amber-400' : undefined}>{p.paidDays}</span>),
    },
    { key: 'gross', header: 'Gross', className: 'text-right', cell: (p) => money(p.grossSalary) },
    { key: 'deductions', header: 'Deductions', className: 'text-right', cell: (p) => money(p.totalDeductions) },
    { key: 'net', header: 'Net pay', className: 'text-right', cell: (p) => <span className="font-medium">{money(p.netSalary)}</span> },
  ];

  const s = run.status;
  return (
    <>
      <Link href="/app/payroll" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Payroll</Link>
      <PageHeader
        title={`${run.runType === 2 ? 'Off-cycle payroll' : 'Payroll'} · ${period}${run.branchName ? ` · ${run.branchName}` : ''}`}
        description={
          <span className="flex flex-wrap items-center gap-2">
            <PayrollStatusBadge status={s} />
            {run.runType === 2 && run.reason && <span>{run.reason} ·</span>}
            {run.processedAt && <span>Calculated {formatDate(run.processedAt)}</span>}
            {run.approvedAt && <span>· approved {formatDate(run.approvedAt)}</span>}
            {run.disbursedAt && <span>· paid {formatDate(run.disbursedAt)}</span>}
          </span>
        }
        actions={
          <>
            {canExport && (s === 3 || s === 4) && <Button variant="secondary" loading={busy === 'export'} onClick={exportFile}><Download className="h-4 w-4" /> Bank file</Button>}
            {canExport && (s === 3 || s === 4) && run.payslips.length > 0 && <Button variant="secondary" loading={busy === 'payslips'} title={PayrollMessages.PayslipsZipHint} onClick={downloadPayslips}><FileArchive className="h-4 w-4" /> Payslips (ZIP)</Button>}
            {canManage && s !== 4 && s !== 5 && <Button variant="secondary" onClick={() => setAction('cancel')}><Ban className="h-4 w-4" /> Cancel run</Button>}
            {canProcess && run.runType !== 2 && (s === 1 || s === 2) && <Button variant="secondary" loading={busy === 'recalc'} onClick={recalc}><RefreshCw className="h-4 w-4" /> Calculate again</Button>}
            {canApprove && s === 2 && (
              <Button disabled={run.payslips.length === 0 || !approvals?.canApprove} title={approvals?.cannotApproveReason ?? undefined} onClick={() => setAction('approve')}>
                <CheckCircle2 className="h-4 w-4" /> {waiting ? PayrollApprovalMessages.ApproveAs(waiting) : 'Approve'}
              </Button>
            )}
            {canDisburse && s === 3 && <Button onClick={() => setAction('disburse')}><Wallet className="h-4 w-4" /> Mark as paid</Button>}
          </>
        }
      />

      <div className="space-y-6">
        {s === 5 && <Alert tone="danger" title="This run is cancelled">{run.runType === 2 ? 'Employees cannot see these payslips. Add a new off-cycle run to make the correction.' : 'Employees cannot see these payslips. Run the month again from the payroll list to recalculate it.'}</Alert>}
        {missing != null && missing > 0 && (
          <Alert tone="warning" title={`${missing} ${missing === 1 ? 'employee has' : 'employees have'} no salary`}>
            They were employed this month but have no salary assigned, so they got no payslip. Set their salary on their employee profile, then calculate again.
          </Alert>
        )}
        <NoPanAlert people={run.taxedWithoutPan} canOpen={canOpenEmployees} />
        {canApprove && s === 2 && approvals?.cannotApproveReason && <Alert tone="info" title={approvals.cannotApproveReason} />}
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <Stat label="Payslips" value={run.payslips.length} />
          <Stat label="Gross pay" value={formatMoney(run.totalGrossPay)} />
          <Stat label="Deductions" value={formatMoney(run.totalDeductions)} />
          <Stat label="Net pay" value={formatMoney(run.totalNetPay)} />
        </div>
        {approvals && <ApprovalCard runId={run.id} period={period} approvals={approvals} onChanged={refresh} />}
        <Card>
          <CardHeader
            title="Payslips"
            actions={<Input aria-label="Search payslips" placeholder="Search name or code" className="w-56" value={search} onChange={(e) => setSearch(e.target.value)} />}
          />
          <DataTable
            columns={columns}
            rows={rows}
            rowKey={(p) => p.id}
            onRowClick={setOpen}
            empty={<EmptyState title={search ? 'No matching payslips' : 'No payslips'} description={search ? undefined : 'Nobody employed this month has a salary assigned.'} />}
          />
        </Card>
      </div>

      <PayslipModal
        payslip={open}
        onOpenChange={(v) => !v && setOpen(null)}
        onDownloadPdf={s === 3 || s === 4 ? (p) => svc.payslipPdf(run.id, p.employeeId) : undefined}
      />
      <ConfirmModal
        open={!!current}
        onOpenChange={(v) => !v && setAction(null)}
        title={current?.title ?? ''}
        description={current?.description}
        confirmLabel={current?.label ?? ''}
        danger={action === 'cancel'}
        onConfirm={async () => { try { await current!.run(); await refresh(); } catch (e) { fail(e); } }}
      />
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  return (
    <RequirePermission permission={Permissions.PayrollView}>
      {isUuid(id) ? <RunDetail id={id} /> : <LinkOutOfDate listHref="/app/payroll" listLabel="Payroll" />}
    </RequirePermission>
  );
}
