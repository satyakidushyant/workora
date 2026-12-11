'use client';

import { FilePlus2, Play } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { PayrollStatusBadge } from '@/features/payroll/components/payroll-status';
import { PayrollTabs } from '@/features/payroll/components/payroll-tabs';
import { OffCycleModal } from '@/features/payroll/components/off-cycle-modal';
import { RunPayrollModal } from '@/features/payroll/components/run-payroll-modal';
import { scopeLabel } from '@/features/payroll/coverage';
import { formatMoney, periodLabel } from '@/features/payroll/format';
import { usePayrollRuns } from '@/features/payroll/hooks/usePayroll';
import { PayrollStatus, type PayrollRun, type PayrollStatusCode } from '@/features/payroll/types';

const PAGE_SIZE = 12;
const money = (v: number) => <span className="tabular-nums">{formatMoney(v)}</span>;

function PayrollRunsPage() {
  const router = useRouter();
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('');
  const { data, error, isLoading, mutate } = usePayrollRuns({
    pageNumber: page, pageSize: PAGE_SIZE, status: status ? (Number(status) as PayrollStatusCode) : undefined,
  });
  const canManage = useHasPermission(Permissions.PayrollManage);
  const [runOpen, setRunOpen] = useState(false);
  const [offCycleOpen, setOffCycleOpen] = useState(false);

  const columns: Column<PayrollRun>[] = [
    {
      key: 'month', header: 'Month',
      cell: (r) => (
        <span className="flex flex-wrap items-center gap-2">
          <span className="font-medium text-slate-900 dark:text-slate-100">{periodLabel(r.periodMonth, r.periodYear)}</span>
          {r.runType === 2 && <span title={r.reason ?? undefined}><Badge tone="info">Off-cycle</Badge></span>}
        </span>
      ),
    },
    { key: 'scope', header: 'Who', cell: (r) => <span className={r.branchName ? '' : 'text-slate-500'}>{scopeLabel(r.branchName)}</span> },
    { key: 'people', header: 'Payslips', cell: (r) => <span className="tabular-nums">{r.totalEmployees}</span> },
    { key: 'gross', header: 'Gross', className: 'text-right', cell: (r) => money(r.totalGrossPay) },
    { key: 'deductions', header: 'Deductions', className: 'text-right', cell: (r) => money(r.totalDeductions) },
    { key: 'net', header: 'Net pay', className: 'text-right', cell: (r) => <span className="font-medium">{money(r.totalNetPay)}</span> },
    { key: 'status', header: 'Status', cell: (r) => <PayrollStatusBadge status={r.status} /> },
  ];

  return (
    <>
      <PageHeader
        title="Payroll"
        description="Monthly payroll runs of the active company. Calculate, check, approve, then mark as paid."
        actions={canManage && (
          <>
            <Button variant="secondary" onClick={() => setOffCycleOpen(true)}><FilePlus2 className="h-4 w-4" /> Off-cycle run</Button>
            <Button onClick={() => setRunOpen(true)}><Play className="h-4 w-4" /> Run payroll</Button>
          </>
        )}
      />
      <PayrollTabs />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="pr-status">
            <Select id="pr-status" className="w-48" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              <option value="">All runs</option>
              {Object.entries(PayrollStatus).filter(([v]) => v !== '1').map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(r) => r.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(r) => router.push(`/app/payroll/runs/${r.id}`)}
          empty={<EmptyState title="No payroll runs yet" description={canManage ? 'Use “Run payroll” to calculate a month.' : undefined} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <RunPayrollModal open={runOpen} onOpenChange={setRunOpen} />
      {canManage && <OffCycleModal open={offCycleOpen} onOpenChange={setOffCycleOpen} />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PayrollView}><PayrollRunsPage /></RequirePermission>;
}
