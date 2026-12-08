'use client';

import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { PayslipModal } from '@/features/payroll/components/payslip-modal';
import { formatMoney, periodLabel } from '@/features/payroll/format';
import { useMyPayslips } from '@/features/payroll/hooks/usePayroll';
import { payrollService } from '@/features/payroll/services/payroll.service';
import { PaymentStatus, type Payslip } from '@/features/payroll/types';

function MyPayslips() {
  const thisYear = new Date().getFullYear();
  const [year, setYear] = useState(thisYear);
  const { data, error, isLoading, mutate } = useMyPayslips(year);
  const [open, setOpen] = useState<Payslip | null>(null);

  const columns: Column<Payslip>[] = [
    {
      key: 'month', header: 'Month',
      cell: (p) => (
        <span className="flex flex-wrap items-center gap-2">
          <span className="font-medium text-slate-900 dark:text-slate-100">{periodLabel(p.periodMonth, p.periodYear)}</span>
          {p.isOffCycle && <Badge tone="info">Off-cycle</Badge>}
        </span>
      ),
    },
    { key: 'gross', header: 'Gross', className: 'text-right', cell: (p) => <span className="tabular-nums">{formatMoney(p.grossSalary)}</span> },
    { key: 'deductions', header: 'Deductions', className: 'text-right', cell: (p) => <span className="tabular-nums">{formatMoney(p.totalDeductions)}</span> },
    { key: 'net', header: 'Net pay', className: 'text-right', cell: (p) => <span className="font-medium tabular-nums">{formatMoney(p.netSalary)}</span> },
    { key: 'status', header: 'Payment', cell: (p) => <span className="text-sm text-slate-600 dark:text-slate-300">{PaymentStatus[p.paymentStatus]}</span> },
  ];

  return (
    <>
      <PageHeader title="My payslips" description="Your payslips appear here once payroll for the month is approved." />
      <Card>
        <div className="flex items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Year" htmlFor="ps-year">
            <Select id="ps-year" className="w-32" value={year} onChange={(e) => setYear(Number(e.target.value))}>
              {Array.from({ length: 5 }, (_, i) => thisYear - i).map((y) => <option key={y} value={y}>{y}</option>)}
            </Select>
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data}
          rowKey={(p) => p.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={setOpen}
          empty={<EmptyState title={`No payslips for ${year}`} />}
        />
      </Card>
      <PayslipModal payslip={open} onOpenChange={(v) => !v && setOpen(null)} onDownloadPdf={(p) => payrollService.myPayslipPdf(p.id)} />
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Payroll}>
      <RequirePermission permission={Permissions.PayrollSelf}>
        {linked ? <MyPayslips /> : <><PageHeader title="My payslips" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
