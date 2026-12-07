import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { toInputTime } from './time';
import type { ShiftSlot, ShiftSwap, ShiftSwapStatusCode, SwapAction } from './types';

export const swapTones: Record<ShiftSwapStatusCode, BadgeTone> = { 1: 'warning', 2: 'info', 3: 'success', 4: 'neutral', 5: 'danger', 6: 'neutral' };

/** "Night 21:00 – 06:00 (next day)"; a shift that ends at or before its start ends the next day. */
export function slotText(s: ShiftSlot): string {
  const nextDay = s.endTime <= s.startTime;
  return `${s.name} ${toInputTime(s.startTime)} – ${toInputTime(s.endTime)}${nextDay ? ' (next day)' : ''}`;
}

/** The ISO day `days` after `iso` ("2027-03-01" + 1 = "2027-03-02"), in UTC so time zones do not shift it. */
export function addDaysIso(iso: string, days: number): string {
  const d = new Date(`${iso}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + days);
  return d.toISOString().slice(0, 10);
}

/** The actions the viewer has on a swap, in the order shown. */
export function swapActions(s: Pick<ShiftSwap, 'canAnswer' | 'canApprove' | 'canReject' | 'canCancel'>): SwapAction[] {
  const out: SwapAction[] = [];
  if (s.canCancel) out.push('cancel');
  if (s.canReject) out.push('reject');
  if (s.canAnswer) out.push('decline', 'accept');
  if (s.canApprove) out.push('approve');
  return out;
}

/** Actions that take a note. */
export const takesNote = (a: SwapAction) => a !== 'cancel';
