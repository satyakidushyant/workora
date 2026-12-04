'use client';

import { Card } from '@workora/shared/components/ui/card';
import { formatKm, seenAgo } from '../format';
import { FieldMessages as Msg } from '../messages';
import type { FieldDay } from '../types';

/** Visits, distance, last seen and battery of a day as small figures. */
export function DaySummary({ day, now }: { day: FieldDay; now: Date }) {
  const figures = [
    { label: Msg.Visits, value: String(day.visits.length) },
    { label: Msg.Km, value: formatKm(day.km) },
    { label: Msg.LastSeen, value: day.lastSeenAt ? seenAgo(day.lastSeenAt, now) : '—' },
    ...(day.battery != null ? [{ label: Msg.Battery, value: `${day.battery}%` }] : []),
  ];
  return (
    <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
      {figures.map((f) => (
        <Card key={f.label} className="p-4">
          <span className="block text-sm text-slate-500">{f.label}</span>
          <span className="mt-1 block text-xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{f.value}</span>
        </Card>
      ))}
    </div>
  );
}
