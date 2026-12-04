import { format, parseISO } from 'date-fns';
import { FieldMessages as Msg } from './messages';
import type { FieldPoint, FieldPointKindCode } from './types';

/** "3.4 km"; whole kilometres without decimals. */
export function formatKm(km: number): string {
  const rounded = Math.round(km * 10) / 10;
  return `${Number.isInteger(rounded) ? rounded.toFixed(0) : rounded.toFixed(1)} km`;
}

/** "45 min", "1 h 20 min", "2 h". */
export function duration(fromIso: string, toIso: string): string {
  const minutes = Math.max(0, Math.round((parseISO(toIso).getTime() - parseISO(fromIso).getTime()) / 60000));
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  if (h === 0) return `${m} min`;
  return m === 0 ? `${h} h` : `${h} h ${m} min`;
}

/** "just now", "5 min ago", "2 h ago", else the time "14:05". */
export function seenAgo(iso: string, now: Date): string {
  const minutes = Math.floor((now.getTime() - parseISO(iso).getTime()) / 60000);
  if (minutes < 1) return 'just now';
  if (minutes < 60) return `${minutes} min ago`;
  if (minutes < 12 * 60) return `${Math.floor(minutes / 60)} h ago`;
  return format(parseISO(iso), 'd MMM, HH:mm');
}

export const timeOf = (iso: string) => format(parseISO(iso), 'HH:mm');

/** The day of a time, yyyy-MM-dd, in the browser's time zone. */
export const dayOf = (date: Date) => format(date, 'yyyy-MM-dd');

/** OpenStreetMap at a location. */
export function mapLink(latitude: number, longitude: number): string {
  return `https://www.openstreetmap.org/?mlat=${latitude}&mlon=${longitude}#map=16/${latitude}/${longitude}`;
}

export interface SketchPoint { x: number; y: number; kind: FieldPointKindCode }

/**
 * Fits the route into a width × height box with padding, keeping north up and distances in proportion
 * (longitude shrunk by the cosine of the latitude). One point, or points all in one place, sit in the middle.
 */
export function sketch(points: FieldPoint[], width: number, height: number, pad = 12): SketchPoint[] {
  if (points.length === 0) return [];
  const meanLat = points.reduce((s, p) => s + p.latitude, 0) / points.length;
  const k = Math.cos((meanLat * Math.PI) / 180);
  const xs = points.map((p) => p.longitude * k);
  const ys = points.map((p) => p.latitude);
  const [minX, maxX, minY, maxY] = [Math.min(...xs), Math.max(...xs), Math.min(...ys), Math.max(...ys)];
  const spanX = maxX - minX;
  const spanY = maxY - minY;
  const scale = Math.min(spanX > 0 ? (width - 2 * pad) / spanX : Infinity, spanY > 0 ? (height - 2 * pad) / spanY : Infinity);
  const s = Number.isFinite(scale) ? scale : 0;
  const offX = (width - spanX * s) / 2;
  const offY = (height - spanY * s) / 2;
  return points.map((p, i) => ({
    x: Math.round((offX + ((xs[i] ?? 0) - minX) * s) * 10) / 10,
    y: Math.round((height - offY - ((ys[i] ?? 0) - minY) * s) * 10) / 10,
    kind: p.kind,
  }));
}

/** The browser's geolocation error as a sentence. */
export function locationError(code: number | 'unsupported'): string {
  if (code === 'unsupported') return Msg.LocationUnsupported;
  return code === 1 ? Msg.LocationDenied : code === 3 ? Msg.LocationTimeout : Msg.LocationUnavailable;
}
