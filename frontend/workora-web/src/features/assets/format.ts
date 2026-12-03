import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { AssetStatusCode } from './types';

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

/** Whole days from one ISO date to another (or to today), for "held for" text. */
export function daysBetween(from: string, to: string): number {
  return Math.round((Date.parse(to) - Date.parse(from)) / 86_400_000);
}

/** "3 days", "1 day", "same day". */
export function heldFor(from: string, to: string): string {
  const d = daysBetween(from, to);
  return d <= 0 ? 'same day' : d === 1 ? '1 day' : `${d} days`;
}
