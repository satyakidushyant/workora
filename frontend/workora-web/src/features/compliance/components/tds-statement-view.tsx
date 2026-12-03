'use client';

import { Printer } from 'lucide-react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList } from '@workora/shared/components/ui/card';
import { formatMoney, periodLabel } from '@/features/payroll/format';
import { financialYearLabel } from '../format';
import { TaxRegime, type TdsStatement } from '../types';
import { DeclarationStatusBadge } from './declaration-status';

const money = (v: number) => <span className="tabular-nums">{formatMoney(v)}</span>;

/** Yearly salary and tax deducted, month by month, with the declaration on file. Printable. */
export function TdsStatementView({ statement: s }: { statement: TdsStatement }) {
  const d = s.declaration;
  return (
    <div className="space-y-6">
      <Card>
        <CardHeader
          title={`TDS statement ${financialYearLabel(s.financialYearStart)}`}
          description={`${s.companyName} · April ${s.financialYearStart} to March ${s.financialYearStart + 1}`}
          actions={<Button size="sm" variant="secondary" className="print:hidden" onClick={() => window.print()}><Printer className="h-4 w-4" /> Print</Button>}
        />
        <CardBody>
          <DefinitionList items={[
            { label: 'Employee', value: `${s.employeeName} (${s.employeeCode})` },
            { label: 'PAN', value: s.pan ?? <span className="text-amber-700 dark:text-amber-400">Not on file</span> },
            { label: 'Gross salary paid', value: money(s.totalGross) },
            { label: 'Tax deducted (TDS)', value: money(s.totalTds) },
          ]} />
        </CardBody>
        <div className="overflow-x-auto border-t border-slate-200 dark:border-slate-800">
          <table className="w-full text-sm">
            <thead>
              <tr className="text-left text-xs font-medium text-slate-500">
                <th className="px-4 py-2">Month</th>
                <th className="px-4 py-2 text-right">Gross</th>
                <th className="px-4 py-2 text-right">TDS</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
              {s.months.map((m) => (
                <tr key={`${m.year}-${m.month}`}>
                  <td className="px-4 py-2 text-slate-900 dark:text-slate-100">{periodLabel(m.month, m.year)}</td>
                  <td className="px-4 py-2 text-right">{m.hasPayslip ? money(m.gross) : <span className="text-slate-400">—</span>}</td>
                  <td className="px-4 py-2 text-right">{m.hasPayslip ? money(m.tds) : <span className="text-slate-400">—</span>}</td>
                </tr>
              ))}
            </tbody>
            <tfoot>
              <tr className="border-t border-slate-200 font-medium dark:border-slate-700">
                <td className="px-4 py-2">Total</td>
                <td className="px-4 py-2 text-right">{money(s.totalGross)}</td>
                <td className="px-4 py-2 text-right">{money(s.totalTds)}</td>
              </tr>
            </tfoot>
          </table>
        </div>
        <p className="border-t border-slate-200 px-4 py-3 text-xs text-slate-500 dark:border-slate-800">
          Only months with approved payroll are counted. This is a salary statement, not Form 16; the employer issues Form 16 from TRACES.
        </p>
      </Card>

      <Card>
        <CardHeader title="Investment declaration" actions={d && <DeclarationStatusBadge status={d.status} />} />
        <CardBody>
          {!d ? <p className="text-sm text-slate-500">No declaration for this year.</p> : (
            <DefinitionList items={[
              { label: 'Tax regime', value: TaxRegime[d.regime] },
              { label: 'Section 80C', value: money(d.section80C) },
              { label: 'Section 80D', value: money(d.section80D) },
              { label: 'Rent paid in the year', value: money(d.rentPaidAnnual) },
              { label: 'Home loan interest', value: money(d.homeLoanInterest) },
              { label: 'Other deductions', value: money(d.otherDeductions) },
            ]} />
          )}
        </CardBody>
      </Card>
    </div>
  );
}
