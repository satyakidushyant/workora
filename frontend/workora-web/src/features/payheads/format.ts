import { formatMoney } from '@/features/payroll/format';
import type { Payhead } from './types';

/** "₹1,600.00 a month", "40% of basic", "0.75% of gross", "= MIN(BASIC * 0.12, 1800)". */
export function valueText(p: Pick<Payhead, 'calculationType' | 'defaultValue'> & { formula?: string | null }): string {
  if (p.calculationType === 4) return `= ${p.formula ?? ''}`;
  if (p.calculationType === 1) return `${formatMoney(p.defaultValue)} a month`;
  return `${p.defaultValue}% of ${p.calculationType === 2 ? 'basic' : 'gross'}`;
}

/** Earnings and deductions, each by name. */
export function split(items: Payhead[]): { earnings: Payhead[]; deductions: Payhead[] } {
  const byName = (a: Payhead, b: Payhead) => a.name.localeCompare(b.name);
  return {
    earnings: items.filter((p) => p.type === 1).sort(byName),
    deductions: items.filter((p) => p.type === 2).sort(byName),
  };
}

/** The payheads a structure form may still add: offered ones whose code is not in it yet. */
export function addable(items: Payhead[], usedCodes: string[]): Payhead[] {
  const used = new Set(usedCodes.map((c) => c.trim().toUpperCase()));
  return items.filter((p) => p.isActive && !used.has(p.code)).sort((a, b) => a.type - b.type || a.name.localeCompare(b.name));
}
