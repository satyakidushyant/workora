import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { DisbursementFile, OffCycleLine, PayrollRun, PayrollStatusCode, SalaryAssignment, SalaryComponentInput } from './types';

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
    if (c.type !== 1 || c.calculationType === 3 || c.calculationType === 4) continue;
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
    if (c.type !== 2 || c.calculationType === 4) continue;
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

/** Paid, recovered and net per employee of off-cycle lines, and the employees whose net would be below zero. */
export function offCycleTotals(lines: Pick<OffCycleLine, 'employeeId' | 'type' | 'amount'>[]) {
  const byEmployee = new Map<number, number>();
  let paid = 0;
  let recovered = 0;
  for (const l of lines) {
    const amount = Number.isFinite(l.amount) ? l.amount : 0;
    if (!l.employeeId) continue;
    if (l.type === 2) recovered += amount; else paid += amount;
    byEmployee.set(l.employeeId, (byEmployee.get(l.employeeId) ?? 0) + (l.type === 2 ? -amount : amount));
  }
  const belowZero = [...byEmployee].filter(([, net]) => net < -0.004).map(([id]) => id);
  return { paid, recovered, net: paid - recovered, employees: byEmployee.size, belowZero };
}

/** Regular runs that are approved or paid (the months an off-cycle run can correct), newest first. */
export function lockedRuns(runs: PayrollRun[]): PayrollRun[] {
  return runs
    .filter((r) => (r.runType ?? 1) === 1 && (r.status === 3 || r.status === 4))
    .sort((a, b) => b.periodYear - a.periodYear || b.periodMonth - a.periodMonth);
}

/** "₹1,600.00", "40% of basic", "0.75% of gross", or the formula itself. */
export function componentValueText(c: Pick<SalaryComponentInput, 'calculationType' | 'defaultValue' | 'formula'>): string {
  if (c.calculationType === 4) return c.formula ?? '';
  if (c.calculationType === 1) return formatMoney(c.defaultValue);
  return `${c.defaultValue}% of ${c.calculationType === 2 ? 'basic' : 'gross'}`;
}

/** Whether any line is worked out by a formula; then only the server can work the example out. */
export function hasFormula(components: Pick<SalaryComponentInput, 'calculationType'>[]): boolean {
  return components.some((c) => Number(c.calculationType) === 4);
}

/** The form field of a server error on a structure line: "Components[2].Formula" is "components.2.formula"; null for others. */
export function componentErrorPath(field: string | null | undefined): string | null {
  const m = /^components\[(\d+)\]\.(\w+)$/i.exec(field ?? '');
  if (!m?.[1] || !m[2]) return null;
  return `components.${m[1]}.${m[2].charAt(0).toLowerCase()}${m[2].slice(1)}`;
}

/** Which statutory wages an earning counts towards: "PF and ESI wages", "PF wages", "ESI wages"; null for none or a deduction. */
export function wageText(c: { type: number; isPfWage?: boolean; isEsiWage?: boolean }): string | null {
  if (Number(c.type) !== 1) return null;
  if (c.isPfWage && c.isEsiWage) return 'PF and ESI wages';
  if (c.isPfWage) return 'PF wages';
  if (c.isEsiWage) return 'ESI wages';
  return null;
}
