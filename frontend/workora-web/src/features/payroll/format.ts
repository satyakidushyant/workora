import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { DisbursementFile, PayrollStatusCode, SalaryAssignment, SalaryComponentInput } from './types';

const money = new Intl.NumberFormat('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** "1,23,456.00" (the company's currency is implied). */
export function formatMoney(value: number | null | undefined): string {
  return value == null ? '—' : money.format(value);
}

/** "November 2026". */
export function periodLabel(month: number, year: number): string {
  return new Date(year, month - 1, 1).toLocaleDateString('en-GB', { month: 'long', year: 'numeric' });
}

export function payrollTone(status: PayrollStatusCode): BadgeTone {
  switch (status) {
    case 2: return 'warning';
    case 3: return 'info';
    case 4: return 'success';
    case 5: return 'danger';
    default: return 'neutral';
  }
}

const round = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;

/**
 * A full month's pay for a monthly basic, worked out like the server (PayrollCalculator): earnings first,
 * "% of gross" earnings on the other earnings, deductions on the final gross. Used for previews only.
 */
export function estimatePay(basic: number, components: Pick<SalaryComponentInput, 'type' | 'calculationType' | 'defaultValue'>[]) {
  let earnings = round(basic);
  for (const c of components) {
    if (c.type !== 1 || c.calculationType === 3) continue;
    earnings += c.calculationType === 1 ? round(c.defaultValue) : round((basic * c.defaultValue) / 100);
  }
  const baseGross = earnings;
  let gross = baseGross;
  for (const c of components) {
    if (c.type === 1 && c.calculationType === 3) gross += round((baseGross * c.defaultValue) / 100);
  }
  gross = round(gross);
  let deductions = 0;
  for (const c of components) {
    if (c.type !== 2) continue;
    deductions += c.calculationType === 1 ? round(c.defaultValue) : c.calculationType === 2 ? round((basic * c.defaultValue) / 100) : round((gross * c.defaultValue) / 100);
  }
  deductions = round(deductions);
  return { gross, deductions, net: Math.max(0, round(gross - deductions)) };
}

/** The salary in force on <today> (yyyy-MM-dd), else the next one that starts later. */
export function currentSalary(history: SalaryAssignment[], today: string): SalaryAssignment | null {
  const now = history.find((a) => a.effectiveFrom <= today && (!a.effectiveTo || a.effectiveTo >= today));
  if (now) return now;
  const upcoming = history.filter((a) => a.effectiveFrom > today).sort((a, b) => a.effectiveFrom.localeCompare(b.effectiveFrom));
  return upcoming[0] ?? null;
}

const csvCell = (v: string | number | null) => {
  const s = v == null ? '' : String(v);
  return /[",\n\r]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s;
};

/** The bank transfer list as CSV (one row per payslip). */
export function disbursementCsv(file: DisbursementFile): string {
  const head = ['Employee code', 'Employee name', 'Amount', 'Account holder', 'Bank', 'Account number', 'Branch code'];
  const rows = file.rows.map((r) => [r.employeeCode, r.employeeName, r.amount.toFixed(2), r.accountHolderName, r.bankName, r.accountNumber, r.branchCode]);
  return [head, ...rows].map((row) => row.map(csvCell).join(',')).join('\r\n');
}

const dayCount = (n: number) => `${Number.isInteger(n) ? n : n.toFixed(1)} day${n === 1 ? '' : 's'}`;

/** "28.5 days paid · 1.5 days loss of pay", "30 days paid", or null when the payslip did not keep its days. */
export function payDaysText(paidDays: number | null | undefined, lopDays: number | null | undefined): string | null {
  if (paidDays == null) return null;
  const paid = `${dayCount(paidDays)} paid`;
  return lopDays ? `${paid} · ${dayCount(lopDays)} loss of pay` : paid;
}
