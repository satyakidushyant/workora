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
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { ComplianceTabs } from '@/features/compliance/components/compliance-tabs';
import { missingIdsSummary, previousMonth, saveFile } from '@/features/compliance/format';
import { useStatutoryReport } from '@/features/compliance/hooks/useCompliance';
import { complianceService as svc } from '@/features/compliance/services/compliance.service';
import type { ReturnKind, StatutoryRow } from '@/features/compliance/types';
import { formatMoney, periodLabel } from '@/features/payroll/format';
import { PayrollStatus } from '@/features/payroll/types';
import { currentMonth, monthRange } from '@/lib/dates';

const money = (v: number) => <span className="tabular-nums">{formatMoney(v)}</span>;
const files: { kind: ReturnKind; label: string }[] = [
  { kind: 'ecr', label: 'EPF ECR' },
  { kind: 'esic', label: 'ESIC return' },
  { kind: 'pt', label: 'PT register' },
];

function MonthlyReturns() {
  const [month, setMonth] = useState(() => previousMonth(currentMonth()));
  const { year, month: m } = monthRange(month);
  const { data: r, error, isLoading, mutate } = useStatutoryReport(m, year);
  const canExport = useHasPermission(Permissions.ComplianceExport);
  const [busy, setBusy] = useState<ReturnKind | null>(null);

  const download = async (kind: ReturnKind) => {
    setBusy(kind);
    try {
      saveFile(await svc.returnFile(kind, m, year));
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const columns: Column<StatutoryRow>[] = [
    { key: 'emp', header: 'Employee', cell: (x) => (
      <Link href={`/app/employees/${x.employeeId}`} className="block" onClick={(e) => e.stopPropagation()}>
        <span className="font-medium text-slate-900 hover:underline dark:text-slate-100">{x.employeeName}</span>
        <span className="block text-xs text-slate-500">{x.employeeCode}</span>
      </Link>
    ) },
    { key: 'gross', header: 'Gross', className: 'text-right', cell: (x) => money(x.grossWages) },
    { key: 'wages', header: 'PF / ESI wages', className: 'text-right', cell: (x) => (
      <span className="text-xs text-slate-600 dark:text-slate-300">{x.pfEmployee > 0 ? money(x.epfWages) : '—'} / {x.esiEmployee > 0 ? money(x.esiWages) : '—'}</span>
    ) },
    { key: 'pf', header: 'PF (employee)', className: 'text-right', cell: (x) => (
      <span>{money(x.pfEmployee)}{x.pfEmployee > 0 && !x.uan && <span className="block text-xs text-amber-700 dark:text-amber-400">No UAN</span>}</span>
    ) },
    { key: 'pfer', header: 'PF (employer)', className: 'text-right', cell: (x) => money(x.pfEmployerEps + x.pfEmployerDifference) },
    { key: 'esi', header: 'ESI (employee)', className: 'text-right', cell: (x) => (
      <span>{money(x.esiEmployee)}{x.esiEmployee > 0 && !x.esicNumber && <span className="block text-xs text-amber-700 dark:text-amber-400">No ESIC no.</span>}</span>
    ) },
    { key: 'esier', header: 'ESI (employer)', className: 'text-right', cell: (x) => money(x.esiEmployer) },
    { key: 'pt', header: 'PT', className: 'text-right', cell: (x) => money(x.professionalTax) },
    { key: 'tds', header: 'TDS', className: 'text-right', cell: (x) => (
      <span>{money(x.tds)}{x.tds > 0 && !x.pan && <span className="block text-xs text-amber-700 dark:text-amber-400">No PAN</span>}</span>
    ) },
  ];

  const missing = r ? missingIdsSummary(r) : null;

  return (
    <>
      <PageHeader
        title="Compliance"
        description="PF, ESI, professional tax and TDS due for a month, from its approved payroll."
        actions={canExport && r?.isFinal && files.map((f) => (
          <Button key={f.kind} variant="secondary" loading={busy === f.kind} onClick={() => download(f.kind)}><Download className="h-4 w-4" /> {f.label}</Button>
        ))}
      />
      <ComplianceTabs />
      <CompanyNote />
      <div className="mb-4 flex items-end gap-3">
        <Field label="Month" htmlFor="cm-month">
          <Input id="cm-month" type="month" className="w-44" value={month} max={currentMonth()} onChange={(e) => e.target.value && setMonth(e.target.value)} />
        </Field>
      </div>

      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : (
        <div className="space-y-4">
          {r && !r.payrollRunId && <Alert tone="info" title={`No payroll for ${periodLabel(m, year)}`}>Run and approve payroll for the month first.</Alert>}
          {r && r.payrollRunId && !r.isFinal && (
            <Alert tone="warning" title={`Payroll for ${periodLabel(m, year)} is ${r.payrollStatus ? PayrollStatus[r.payrollStatus].toLowerCase() : 'not approved'}`}
              action={<Link href={`/app/payroll/runs/${r.payrollRunId}`} className="font-medium underline">Open payroll</Link>}>
              Returns use approved figures only.
            </Alert>
          )}
          {missing && <Alert tone="warning" title="Some statutory numbers are missing">{missing}. Add them on the employee profile before filing.</Alert>}

          {r?.isFinal && (
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
              <Stat label="Provident fund" value={formatMoney(r.pfEmployee + r.pfEmployerEps + r.pfEmployerDifference)}
                hint={`${r.pfMembers} members · employer ${formatMoney(r.pfEmployerEps + r.pfEmployerDifference)} (pension ${formatMoney(r.pfEmployerEps)})`} />
              <Stat label="ESI" value={formatMoney(r.esiEmployee + r.esiEmployer)} hint={`${r.esiMembers} members · employer ${formatMoney(r.esiEmployer)}`} />
              <Stat label="Professional tax" value={formatMoney(r.professionalTax)} />
              <Stat label="TDS" value={formatMoney(r.tds)} hint={`Total to pay ${formatMoney(r.totalRemittance)}`} />
            </div>
          )}

          <Card>
            <DataTable
              columns={columns}
              rows={r?.rows}
              rowKey={(x) => String(x.payslipId)}
              loading={isLoading}
              empty={<EmptyState title="Nothing to show" description="Statutory figures appear once the month's payroll is approved." />}
            />
          </Card>
          {r?.isFinal && (
            <p className="text-xs text-slate-500">
              Lines coded PF, ESI, PT and TDS in salary structures are read as statutory deductions. Employer PF is 12% of basic, of which 8.33% (on at most 15,000) goes to pension; employer ESI is 3.25% of gross.
            </p>
          )}
        </div>
      )}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.ComplianceView}><MonthlyReturns /></RequirePermission>;
}
