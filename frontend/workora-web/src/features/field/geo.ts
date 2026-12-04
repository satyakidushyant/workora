import { locationError } from './format';
import type { Position } from './types';

/** The device's current location; rejects with a sentence to show. */
export function currentPosition(): Promise<Position> {
  return new Promise((resolve, reject) => {
    if (typeof navigator === 'undefined' || !navigator.geolocation) { reject(new Error(locationError('unsupported'))); return; }
    navigator.geolocation.getCurrentPosition(
      (p) => resolve({ latitude: p.coords.latitude, longitude: p.coords.longitude, accuracy: Number.isFinite(p.coords.accuracy) ? p.coords.accuracy : null }),
      (e) => reject(new Error(locationError(e.code))),
      { enableHighAccuracy: true, timeout: 20_000, maximumAge: 30_000 },
    );
  });
}

/** Round to the precision the API stores (8 decimals). */
export const coord = (v: number) => Math.round(v * 1e8) / 1e8;
