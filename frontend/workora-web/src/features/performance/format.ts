import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { CycleCounts, ReviewStatusCode } from './types';

/** What each rating means. */
export const ratingLabels: Record<number, string> = {
  1: 'Below expectations', 2: 'Partly meets', 3: 'Meets expectations', 4: 'Exceeds expectations', 5: 'Outstanding',
};

export function ratingText(rating: number | null | undefined): string {
  return rating ? `${rating} · ${ratingLabels[rating]}` : '—';
}

export function reviewTone(status: ReviewStatusCode): BadgeTone {
  return status === 4 ? 'success' : status === 5 ? 'info' : status === 3 ? 'warning' : 'neutral';
}

/** Share of reviews that are final, 0 to 100. */
export function cycleProgress(c: CycleCounts): number {
  return c.total === 0 ? 0 : Math.round((c.finalized / c.total) * 100);
}

/** "3 of 10 final". */
export function cycleProgressText(c: CycleCounts): string {
  return c.total === 0 ? 'Nobody added yet' : `${c.finalized} of ${c.total} final`;
}
