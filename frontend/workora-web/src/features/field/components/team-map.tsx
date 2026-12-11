'use client';

import { initials } from '@workora/shared/lib/utils';
import { seenAgo } from '../format';
import { MapsOn } from '../map';
import { FieldMessages as Msg } from '../messages';
import type { FieldPerson } from '../types';
import { TileMap, type MapMarker } from './tile-map';

/** Where each person was last seen on the day: green when online, grey when not; a marker opens the person's day. */
export function TeamMap({ people, onOpen, showCompany }: { people: FieldPerson[]; onOpen: (p: FieldPerson) => void; showCompany?: boolean }) {
  if (!MapsOn) return <p className="p-8 text-center text-sm text-slate-500">{Msg.MapsOff}</p>;
  if (people.length === 0) return <p className="p-8 text-center text-sm text-slate-500">{Msg.NobodyOut}</p>;
  const now = new Date();
  const markers: MapMarker[] = people.map((p) => {
    const [first, ...rest] = p.employeeName.split(' ');
    return {
      key: String(p.employeeId), latitude: p.lastLatitude, longitude: p.lastLongitude, tone: p.online ? 'online' : 'offline',
      text: initials(first, rest.join(' ')),
      label: Msg.MarkerLabel(showCompany && p.companyName ? `${p.employeeName} (${p.companyName})` : p.employeeName, seenAgo(p.lastSeenAt, now), p.openVisitClient),
      onClick: () => onOpen(p),
    };
  });
  return (
    <TileMap markers={markers} height={480} label={Msg.TeamMapLabel(people.length)}>
      <div className="absolute left-2 top-2 flex gap-3 rounded-md bg-white/90 px-2 py-1 text-xs text-slate-700 shadow-sm dark:bg-slate-900/90 dark:text-slate-200">
        <span className="inline-flex items-center gap-1"><span className="h-2.5 w-2.5 rounded-full bg-emerald-600" aria-hidden />{Msg.Online}</span>
        <span className="inline-flex items-center gap-1"><span className="h-2.5 w-2.5 rounded-full bg-slate-500" aria-hidden />{Msg.Offline}</span>
      </div>
    </TileMap>
  );
}
