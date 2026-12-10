/** "75%" or "75.5%"; a dash when nobody is expected in. */
export function percent(rate: number | null): string {
  return rate === null ? '—' : `${Number.isInteger(rate) ? rate : rate.toFixed(1)}%`;
}

/** "14 of 25", or "14" when the plan has no limit. */
export function ofLimit(used: number, limit: number | null): string {
  return limit === null ? String(used) : `${used} of ${limit}`;
}

/** Share of a limit used, 0 to 100; null when there is no limit. */
export function usedShare(used: number, limit: number | null): number | null {
  if (limit === null || limit <= 0) return null;
  return Math.min(100, Math.round((used / limit) * 100));
}

/** Bar colour by how full the plan is. */
export function usageTone(share: number | null): 'ok' | 'warn' | 'full' {
  if (share === null || share < 80) return 'ok';
  return share < 100 ? 'warn' : 'full';
}
