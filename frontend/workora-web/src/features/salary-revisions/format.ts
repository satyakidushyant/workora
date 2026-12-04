import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { formatMoney } from '@/features/payroll/format';
import type { SalaryRevision, SalaryRevisionKind, SalaryRevisionStatusCode } from './types';

export function revisionTone(status: SalaryRevisionStatusCode): BadgeTone {
  switch (status) {
    case 1: return 'warning';
    case 2: return 'info';
    case 3: return 'success';
    case 4: return 'danger';
    default: return 'neutral';
  }
}

/** The new basic, as the API works it out: a percentage rounds to whole rupees (halves away from zero), an amount is added. */
export function previewSalary(current: number, kind: SalaryRevisionKind, value: number): number {
  if (kind === 2) return Math.round((current + value) * 100) / 100;
  const raw = current * (1 + value / 100);
  return Math.sign(raw) * Math.round(Math.abs(raw));
}

/** "+10% (+3,000.00)" or "−5% (−1,500.00)". */
export function changeText(r: Pick<SalaryRevision, 'change' | 'changePercent'>): string {
  const sign = r.change > 0 ? '+' : r.change < 0 ? '−' : '';
  return `${sign}${Math.abs(r.changePercent)}% (${sign}${formatMoney(Math.abs(r.change))})`;
}

/** The first day of next month, the usual date for a revision, but never before <paramref name="earliest"/>. */
export function defaultEffectiveFrom(today: string, earliest: string | null): string {
  const y = Number(today.slice(0, 4));
  const m = Number(today.slice(5, 7));
  const next = m === 12 ? `${y + 1}-01-01` : `${y}-${String(m + 1).padStart(2, '0')}-01`;
  return earliest && earliest > next ? earliest : next;
}
