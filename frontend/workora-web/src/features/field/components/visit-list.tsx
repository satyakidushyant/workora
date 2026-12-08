'use client';

import { MapPin } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { canChangeFiles, duration, formatKm, mapLink, timeOf } from '../format';
import { FieldMessages as Msg } from '../messages';
import type { FieldVisit } from '../types';
import { VisitFiles } from './visit-files';

/**
 * A day's visits in order, with times, kilometres to get there, notes, the client's signature and photos. `editable` is for the
 * caller's own visits: photos can then be added while a visit may still change.
 */
export function VisitList({ visits, now, editable = false }: { visits: FieldVisit[]; now: Date; editable?: boolean }) {
  if (visits.length === 0) return <p className="py-6 text-center text-sm text-slate-500">{Msg.NoVisits}</p>;
  return (
    <ol className="divide-y divide-slate-100 dark:divide-slate-800">
      {visits.map((v) => (
        <li key={v.id} className="py-3">
          <div className="flex flex-wrap items-center gap-2">
            <span className="font-medium text-slate-900 dark:text-slate-100">{v.clientName}</span>
            {v.isOpen && <Badge tone="success">{Msg.Open}</Badge>}
            <span className="ml-auto text-sm tabular-nums text-slate-500">
              {timeOf(v.checkInAt)}–{v.checkOutAt ? timeOf(v.checkOutAt) : '…'} · {duration(v.checkInAt, v.checkOutAt ?? now.toISOString())}
            </span>
          </div>
          <p className="text-sm text-slate-600 dark:text-slate-400">{v.purpose}</p>
          <p className="mt-1 flex flex-wrap items-center gap-x-3 text-xs text-slate-500">
            {v.km > 0 && <span>{Msg.KmToHere(formatKm(v.km))}</span>}
            {v.address && <span>{v.address}</span>}
            <a href={mapLink(v.checkInLatitude, v.checkInLongitude)} target="_blank" rel="noopener noreferrer"
              className="inline-flex items-center gap-1 text-brand-600 hover:underline">
              <MapPin className="h-3 w-3" aria-hidden /> {Msg.OpenMap}
            </a>
          </p>
          {v.notes && <p className="mt-1 whitespace-pre-line text-sm text-slate-700 dark:text-slate-300">{v.notes}</p>}
          <VisitFiles visit={v} editable={editable && canChangeFiles(v, now)} />
        </li>
      ))}
    </ol>
  );
}
