/** One part of today's attendance strip. */
export interface StripPart { key: 'present' | 'leave' | 'notIn'; label: string; count: number; share: number }

/**
 * Splits the active headcount into who is in, who is on leave and who is not in yet. Shares are whole
 * percentages of the headcount that add up to 100; parts with nobody are dropped. Empty when there is no headcount.
 */
export function attendanceStrip(headcount: number, presentToday: number, onLeaveToday: number): StripPart[] {
  if (headcount <= 0) return [];
  const present = Math.min(Math.max(presentToday, 0), headcount);
  const leave = Math.min(Math.max(onLeaveToday, 0), headcount - present);
  const notIn = headcount - present - leave;
  const raw = [
    { key: 'present' as const, label: 'In today', count: present },
    { key: 'leave' as const, label: 'On leave', count: leave },
    { key: 'notIn' as const, label: 'Not in yet', count: notIn },
  ].filter((p) => p.count > 0);
  const parts = raw.map((p) => ({ ...p, share: Math.floor((p.count / headcount) * 100) }));
  let rest = 100 - parts.reduce((a, p) => a + p.share, 0);
  // Give the rounding remainder to the parts with the largest fractions first.
  const byFraction = [...parts].sort((a, b) => (b.count / headcount) * 100 - b.share - ((a.count / headcount) * 100 - a.share));
  for (const p of byFraction) { if (rest <= 0) break; p.share += 1; rest -= 1; }
  return parts;
}
