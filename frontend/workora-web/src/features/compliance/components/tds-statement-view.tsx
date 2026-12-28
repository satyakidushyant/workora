'use client';

import { FileDown, Printer } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { Card, CardBody, CardHeader, DefinitionList } from '@workora/shared/components/ui/card';
import { formatMoney, periodLabel } from '@/features/payroll/format';
import { financialYearLabel, TAX_FORM_FROM, taxFormName } from '../format';
import { ELSEWHERE, RentCity, TaxRegime, type TdsStatement } from '../types';
import { DeclarationStatusBadge } from './declaration-status';

const money = (v: number) => <span className="tabular-nums">{formatMoney(v)}</span>;

/** Yearly salary and tax deducted, month by month, with the declaration on file. Printable; offers the working copy of Form 16 / Form 130 when onForm16 is given. */
export function TdsStatementView({ statement: s, onForm16 }: { statement: TdsStatement; onForm16?: () => Promise<void> }) {
  const d = s.declaration;
  const form = taxFormName(s.financialYearStart);
  const hasForm = onForm16 && s.financialYearStart >= TAX_FORM_FROM;
  const [saving, setSaving] = useState(false);
  const form16 = async () => {
    if (!onForm16) return;
    setSaving(true);
    try {
      await onForm16();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setSaving(false);
    }
  };
  return (
    <div className="space-y-6">
      <Card>
        <CardHeader
          title={`TDS statement ${financialYearLabel(s.financialYearStart)}`}
          description={`${s.companyName} · April ${s.financialYearStart} to March ${s.financialYearStart + 1}`}
          actions={<div className="flex gap-2 print:hidden">
            {hasForm && <Button size="sm" loading={saving} onClick={form16}><FileDown className="h-4 w-4" aria-hidden /> {form} working copy</Button>}
            <Button size="sm" variant="secondary" onClick={() => window.print()}><Printer className="h-4 w-4" aria-hidden /> Print</Button>
          </div>}
        />
        <CardBody>
          <DefinitionList items={[
            { label: 'Employee', value: `${s.employeeName} (${s.employeeCode})` },
            { label: 'PAN', value: s.pan ?? <span className="text-amber-700 dark:text-amber-400">Not on file. Payroll deducts at least 20% tax above the tax-free limit until HR adds it.</span> },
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
          Only months with approved payroll are counted. {hasForm ? `The ${form} working copy is worked out from the same payroll; the tax certificate itself is downloaded from TRACES by the employer.` : `The tax certificate (${form}) is downloaded from TRACES by the employer.`}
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
              ...(d.rentPaidAnnual > 0 ? [{ label: 'City rented in', value: d.rentCity ? RentCity[d.rentCity] : ELSEWHERE }] : []),
              { label: 'Home loan interest', value: money(d.homeLoanInterest) },
              { label: 'Other deductions', value: money(d.otherDeductions) },
              ...(d.previousEmployerIncome > 0 ? [
                { label: 'Salary from an earlier employer', value: money(d.previousEmployerIncome) },
                { label: 'Tax they deducted', value: money(d.previousEmployerTax) },
              ] : []),
            ]} />
          )}
        </CardBody>
      </Card>
    </div>
  );
}
