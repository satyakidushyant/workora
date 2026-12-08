/** The most months one view covers (the server's ConsolidatedPayrollLimits.MaxMonths). */
export const MAX_MONTHS = 24;

/** "2026-04" → "Apr 2026". */
export function monthLabel(month: string): string {
  const [y, m] = month.split('-').map(Number);
  if (!y || !m) return month;
  return new Date(y, m - 1, 1).toLocaleDateString('en-GB', { month: 'short', year: 'numeric' });
}

/** Months from one yyyy-MM to another, both included; 0 or less when the range runs backwards. */
export function monthSpan(from: string, to: string): number {
  const [fy, fm] = from.split('-').map(Number);
  const [ty, tm] = to.split('-').map(Number);
  return (ty! - fy!) * 12 + (tm! - fm!) + 1;
}

/** Why a chosen range cannot be shown, or null when it can. Empty months mean the default range. */
export function rangeProblem(from: string, to: string): 'backwards' | 'too-long' | null {
  if (!from || !to) return null;
  const span = monthSpan(from, to);
  if (span < 1) return 'backwards';
  return span > MAX_MONTHS ? 'too-long' : null;
}
