/** "12.5%", or "—" when there is nothing to compare. */
export function percentLabel(value: number | null | undefined): string {
  return value == null ? '—' : `${new Intl.NumberFormat('en-IN', { maximumFractionDigits: 1 }).format(value)}%`;
}

/** "+4.2%" or "−3%" for a change; "—" when there is none. */
export function changeLabel(value: number | null | undefined): string {
  if (value == null) return '—';
  const sign = value > 0 ? '+' : value < 0 ? '−' : '';
  return `${sign}${percentLabel(Math.abs(value))}`;
}

/** "Nov". */
export function monthShort(month: number): string {
  return new Date(2000, month - 1, 1).toLocaleDateString('en-GB', { month: 'short' });
}

/** "Nov 26" for an axis. */
export function monthYearShort(month: number, year: number): string {
  return `${monthShort(month)} ${String(year).slice(-2)}`;
}

/** "₹1.2L", "₹3.4Cr", "₹950" — short Indian amounts for chart labels. */
export function moneyShort(value: number): string {
  const abs = Math.abs(value);
  const fmt = (n: number) => new Intl.NumberFormat('en-IN', { maximumFractionDigits: 1 }).format(n);
  if (abs >= 1e7) return `₹${fmt(value / 1e7)}Cr`;
  if (abs >= 1e5) return `₹${fmt(value / 1e5)}L`;
  if (abs >= 1e3) return `₹${fmt(value / 1e3)}K`;
  return `₹${fmt(value)}`;
}

/** A bar's length as a share of the longest, in per cent; at least 2 so a non-zero bar stays visible. */
export function barPercent(value: number, max: number): number {
  if (max <= 0 || value <= 0) return 0;
  return Math.max(2, Math.round((value / max) * 1000) / 10);
}

/** Years offered in the year pickers: this year back to five years ago. */
export function recentYears(today = new Date(), count = 6): number[] {
  return Array.from({ length: count }, (_, i) => today.getFullYear() - i);
}

/** Only the choices that are set, so the cache key and the request stay small. */
export function cleanQuery<T extends object>(q: T): Partial<T> {
  return Object.fromEntries(Object.entries(q).filter(([, v]) => v !== undefined && v !== null && v !== false)) as Partial<T>;
}
