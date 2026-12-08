'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { Alert, EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatMoney } from '@/features/payroll/format';
import { PayrollTabs } from '@/features/payroll/components/payroll-tabs';
import { useConsolidatedPayroll } from '@/features/payroll-consolidated/hooks/useConsolidatedPayroll';
import { ConsolidatedPayrollMessages as M } from '@/features/payroll-consolidated/messages';
import { MAX_MONTHS, monthLabel, rangeProblem } from '@/features/payroll-consolidated/range';
import type { ConsolidatedFigures, ConsolidatedPayroll } from '@/features/payroll-consolidated/types';
import { moneyShort } from '@/features/reports/format';

const th = 'px-4 py-2.5 text-left text-xs font-medium text-slate-500';
const td = 'px-4 py-2.5 text-sm tabular-nums';
const num = `${td} text-right`;

function cellTitle(company: string, month: string, f: ConsolidatedFigures) {
  return M.CellTitle(company, month, formatMoney(f.gross), formatMoney(f.deductions), formatMoney(f.net), M.Payslips(f.payslips));
}

function MonthTable({ data }: { data: ConsolidatedPayroll }) {
  const names = new Map(data.companies.map((c) => [c.id, c.name]));
  return (
    <div className="overflow-x-auto">
      <table className="w-full min-w-max">
        <caption className="sr-only">{M.ByMonth}</caption>
        <thead className="border-b border-slate-200 dark:border-slate-800">
          <tr>
            <th scope="col" className={th}>{M.Month}</th>
            {data.companies.map((c) => <th key={c.id} scope="col" className={`${th} text-right`}>{c.name}</th>)}
            <th scope="col" className={`${th} text-right`}>{M.Total}</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
          {data.months.map((m) => (
            <tr key={m.month}>
              <th scope="row" className={`${td} text-left font-medium text-slate-900 dark:text-slate-100`}>
                <span className="flex items-center gap-2">
                  {monthLabel(m.month)}
                  {m.pendingRuns > 0 && <Badge tone="warning">{M.PendingIn(m.pendingRuns)}</Badge>}
                </span>
              </th>
              {m.companies.map((c) => (
                <td key={c.companyId} className={num} title={c.figures.payslips ? cellTitle(names.get(c.companyId) ?? '', monthLabel(m.month), c.figures) : undefined}>
                  {c.figures.payslips ? formatMoney(c.figures.cost) : <span className="text-slate-400">{M.NoPayroll}</span>}
                  {c.hasOffCycle && <span className="ml-1 text-xs text-sky-600 dark:text-sky-400" title={M.OffCycle} aria-label={M.OffCycle}>*</span>}
                </td>
              ))}
              <td className={`${num} font-medium`}>{m.total.payslips ? formatMoney(m.total.cost) : <span className="text-slate-400">{M.NoPayroll}</span>}</td>
            </tr>
          ))}
        </tbody>
        <tfoot className="border-t border-slate-200 dark:border-slate-800">
          <tr>
            <th scope="row" className={`${td} text-left font-semibold`}>{M.Total}</th>
            {data.companies.map((c) => <td key={c.id} className={`${num} font-semibold`}>{formatMoney(c.total.cost)}</td>)}
            <td className={`${num} font-semibold`}>{formatMoney(data.total.cost)}</td>
          </tr>
        </tfoot>
      </table>
    </div>
  );
}

function CompanyTable({ data }: { data: ConsolidatedPayroll }) {
  const heads = [M.Company, 'Payslips', M.Gross, 'Employer PF', 'Employer ESI', M.Cost, M.Net];
  const row = (f: ConsolidatedFigures) => [f.payslips.toLocaleString('en-IN'), formatMoney(f.gross), formatMoney(f.employerPf), formatMoney(f.employerEsi), formatMoney(f.cost), formatMoney(f.net)];
  return (
    <div className="overflow-x-auto">
      <table className="w-full min-w-max">
        <caption className="sr-only">{M.ByCompany}</caption>
        <thead className="border-b border-slate-200 dark:border-slate-800">
          <tr>{heads.map((h, i) => <th key={h} scope="col" className={`${th} ${i ? 'text-right' : ''}`}>{h}</th>)}</tr>
        </thead>
        <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
          {data.companies.map((c) => (
            <tr key={c.id}>
              <th scope="row" className={`${td} text-left font-medium text-slate-900 dark:text-slate-100`}>
                <span className="flex items-center gap-2">{c.name}{c.pendingRuns > 0 && <Badge tone="warning">{M.PendingIn(c.pendingRuns)}</Badge>}</span>
              </th>
              {row(c.total).map((v, i) => <td key={i} className={num}>{v}</td>)}
            </tr>
          ))}
        </tbody>
        <tfoot className="border-t border-slate-200 dark:border-slate-800">
          <tr>
            <th scope="row" className={`${td} text-left font-semibold`}>{M.Total}</th>
            {row(data.total).map((v, i) => <td key={i} className={`${num} font-semibold`}>{v}</td>)}
          </tr>
        </tfoot>
      </table>
    </div>
  );
}

function ConsolidatedPayrollPage() {
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const problem = rangeProblem(from, to);
  const query = problem ? null : { from: from || undefined, to: to || undefined };
  const { data, error, mutate } = useConsolidatedPayroll(query);
  const shownFrom = from || data?.from || '';
  const shownTo = to || data?.to || '';
  const custom = Boolean(from || to);
  // Choosing one end keeps the other end as it is shown.
  const pickFrom = (value: string) => { if (!value) return; setFrom(value); if (!to) setTo(shownTo); };
  const pickTo = (value: string) => { if (!value) return; setTo(value); if (!from) setFrom(shownFrom); };

  return (
    <>
      <PageHeader title={M.Title} description={M.Description} />
      <PayrollTabs />
      <Card className="mb-6">
        <div className="flex flex-wrap items-end gap-3 p-4">
          <Field label={M.From} htmlFor="cp-from">
            <Input id="cp-from" type="month" className="w-44" value={shownFrom} onChange={(e) => pickFrom(e.target.value)} />
          </Field>
          <Field label={M.To} htmlFor="cp-to">
            <Input id="cp-to" type="month" className="w-44" value={shownTo} onChange={(e) => pickTo(e.target.value)} />
          </Field>
          {custom && <Button variant="secondary" onClick={() => { setFrom(''); setTo(''); }}>{M.ThisYear}</Button>}
          <p className="text-sm text-slate-500 sm:ml-auto">{M.OnlyApproved}</p>
        </div>
        {problem && <p role="alert" className="px-4 pb-4 text-sm text-red-600 dark:text-red-400">{problem === 'backwards' ? M.Backwards : M.TooLong(MAX_MONTHS)}</p>}
      </Card>

      {error && !data ? <ErrorState message={error.message} onRetry={() => mutate()} /> : !data ? (
        <div className="space-y-6">
          <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-24" />)}</div>
          <Skeleton className="h-64" />
        </div>
      ) : data.companies.length === 0 ? <EmptyState title={M.NoCompanies} /> : (
        <div className="space-y-6">
          {data.pendingRuns > 0 && <Alert title={M.Pending(data.pendingRuns)}>{M.PendingHint}</Alert>}
          <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
            <Stat label={M.Cost} value={moneyShort(data.total.cost)} hint={M.CostHint} />
            <Stat label={M.Gross} value={moneyShort(data.total.gross)} hint={M.Payslips(data.total.payslips)} />
            <Stat label={M.Employer} value={moneyShort(data.total.employerPf + data.total.employerEsi)}
              hint={M.EmployerHint(moneyShort(data.total.employerPf), moneyShort(data.total.employerEsi))} />
            <Stat label={M.Net} value={moneyShort(data.total.net)} />
          </div>
          <Card>
            <CardHeader title={M.ByMonth} description={M.ByMonthHint} />
            <MonthTable data={data} />
          </Card>
          <Card>
            <CardHeader title={M.ByCompany} description={`${M.ByCompanyHint}: ${monthLabel(data.from)} to ${monthLabel(data.to)}`} />
            <CardBody className="p-0"><CompanyTable data={data} /></CardBody>
          </Card>
        </div>
      )}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PayrollView}><ConsolidatedPayrollPage /></RequirePermission>;
}
