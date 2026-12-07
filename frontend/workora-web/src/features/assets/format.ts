import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { AssetRepair, AssetStatusCode } from './types';

export function assetTone(status: AssetStatusCode): BadgeTone {
  return status === 1 ? 'success' : status === 2 ? 'info' : status === 3 ? 'warning' : 'neutral';
}

/** What can be done with an asset in a status. */
export function assetActions(status: AssetStatusCode) {
  return {
    assign: status === 1,
    takeBack: status === 2,
    repair: status === 1,
    repaired: status === 3,
    retire: status === 1 || status === 3,
  };
}

/** What became of a repair: still in repair, fixed or written off. */
export function repairState(r: Pick<AssetRepair, 'returnedDate' | 'outcome'>): { label: string; tone: BadgeTone } {
  if (!r.returnedDate) return { label: 'In repair', tone: 'warning' };
  return r.outcome === 2 ? { label: 'Written off', tone: 'neutral' } : { label: 'Fixed', tone: 'success' };
}

/** How long a repair took, or has taken so far: "same day", "1 day", "5 days". */
export function repairTook(r: Pick<AssetRepair, 'sentDate' | 'returnedDate'>, today: string): string {
  return heldFor(r.sentDate, r.returnedDate ?? today);
}

/** Whole days from one ISO date to another (or to today), for "held for" text. */
export function daysBetween(from: string, to: string): number {
  return Math.round((Date.parse(to) - Date.parse(from)) / 86_400_000);
}

/** "3 days", "1 day", "same day". */
export function heldFor(from: string, to: string): string {
  const d = daysBetween(from, to);
  return d <= 0 ? 'same day' : d === 1 ? '1 day' : `${d} days`;
}
