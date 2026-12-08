import { format, parseISO } from 'date-fns';
import { FieldMessages as Msg } from './messages';
import { FieldFileKind, type FieldPoint, type FieldPointKindCode, type FieldVisit, type FieldVisitFile } from './types';

/** "3.4 km"; whole kilometres without decimals. */
export function formatKm(km: number): string {
  const rounded = Math.round(km * 10) / 10;
  return `${Number.isInteger(rounded) ? rounded.toFixed(0) : rounded.toFixed(1)} km`;
}

/** "2026-11" as numbers. */
export function splitMonth(value: string): { year: number; month: number } {
  return { year: Number(value.slice(0, 4)), month: Number(value.slice(5, 7)) };
}

/** The month before "yyyy-MM", as "yyyy-MM". */
export function monthBefore(value: string): string {
  const { year, month } = splitMonth(value);
  return month === 1 ? `${year - 1}-12` : `${year}-${String(month - 1).padStart(2, '0')}`;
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

/** Limits of visit photos, as the API checks them. */
export const FileLimits = { MaxPhotos: 5, PhotoMaxBytes: 5 * 1024 * 1024, PhotoTypes: ['image/jpeg', 'image/png', 'image/webp'] } as const;

/** Why a chosen photo cannot be sent, or null when it can. */
export function photoProblem(file: { name: string; size: number; type: string }): string | null {
  if (!(FileLimits.PhotoTypes as readonly string[]).includes(file.type)) return Msg.PhotoNotImage(file.name);
  return file.size > FileLimits.PhotoMaxBytes ? Msg.PhotoTooLarge(file.name) : null;
}

/** Why these photos cannot be added to a visit that has `existing` photos, or null when they can. */
export function photosProblem(files: { name: string; size: number; type: string }[], existing: number): string | null {
  if (existing + files.length > FileLimits.MaxPhotos) return Msg.TooManyPhotos;
  for (const f of files) {
    const problem = photoProblem(f);
    if (problem) return problem;
  }
  return null;
}

/** The India day (yyyy-MM-dd) of a time; Workora's days run on India time. */
export function indiaDay(at: string | Date): string {
  return new Date(new Date(at).getTime() + 5.5 * 3600_000).toISOString().slice(0, 10);
}

/** Whether the signature and photos may still change: while the visit is open, and on the India day of its check-out. */
export function canChangeFiles(visit: Pick<FieldVisit, 'isOpen' | 'checkOutAt'>, now: Date): boolean {
  return visit.isOpen || (!!visit.checkOutAt && indiaDay(visit.checkOutAt) === indiaDay(now));
}

export const signatureOf = (files: FieldVisitFile[]) => files.find((f) => f.kind === FieldFileKind.Signature) ?? null;
export const photosOf = (files: FieldVisitFile[]) => files.filter((f) => f.kind === FieldFileKind.Photo);
