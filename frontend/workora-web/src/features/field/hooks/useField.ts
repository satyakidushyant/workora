import { useEffect, useRef, useState } from 'react';
import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { coord } from '../geo';
import { fieldService as svc } from '../services/field.service';
import type { FieldVisitQuery, PingInput } from '../types';

export function useMyFieldDay(date: string) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.fieldMe(company, date), () => svc.myDay(date));
}

export function useFieldBoard(date: string, allCompanies = false) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.fieldBoard(company, date, allCompanies), () => svc.board(date, allCompanies), { refreshInterval: 60_000 });
}

/** One person's day; pass null to wait. */
export function useFieldDay(employeeId: number | null, date: string) {
  const company = useActiveCompanyUuid();
  return useSWR(employeeId ? keys.fieldDay(company, employeeId, date) : null, () => svc.day(employeeId!, date));
}

export function useFieldVisits(q: FieldVisitQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.fieldVisits(company, q), () => svc.visits(q));
}

export function useTravelAllowance(year: number, month: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.fieldTravel(company, year, month), () => svc.travel(year, month));
}

export function useMyTravelAllowance(year: number, month: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.fieldMyTravel(company, year, month), () => svc.myTravel(year, month));
}

/** After a change: refresh every field view of the active company. */
export function useRefreshField() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('fld'));
}

const SendEveryMs = 120_000;
const MaxQueue = 100;

/**
 * While on, watches the device's location and sends it every 2 minutes. Locations that fail to send are kept (up to 100)
 * and sent with the next one. Returns the last time a location was sent and any error to show.
 */
export function useLocationSharing(on: boolean) {
  const [lastSent, setLastSent] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const latest = useRef<GeolocationPosition | null>(null);
  const queue = useRef<PingInput[]>([]);

  useEffect(() => {
    if (!on) return;
    if (typeof navigator === 'undefined' || !navigator.geolocation) { setError('unsupported'); return; }
    setError(null);
    const watch = navigator.geolocation.watchPosition(
      (p) => { latest.current = p; setError(null); },
      (e) => setError(String(e.code)),
      { enableHighAccuracy: true, maximumAge: 60_000 },
    );
    const send = async () => {
      const p = latest.current;
      if (p) {
        queue.current = [...queue.current, {
          latitude: coord(p.coords.latitude), longitude: coord(p.coords.longitude), recordedAt: new Date(p.timestamp).toISOString(),
          accuracyMeters: Number.isFinite(p.coords.accuracy) ? Math.min(100000, Math.round(p.coords.accuracy)) : null,
        }].slice(-MaxQueue);
      }
      if (queue.current.length === 0) return;
      const batch = queue.current;
      try {
        await svc.ping(batch);
        queue.current = queue.current.slice(batch.length);
        setLastSent(new Date().toISOString());
      } catch {
        // Kept for the next send.
      }
    };
    const first = setTimeout(send, 5_000);
    const timer = setInterval(send, SendEveryMs);
    return () => { navigator.geolocation.clearWatch(watch); clearTimeout(first); clearInterval(timer); };
  }, [on]);

  return { lastSent, error };
}
