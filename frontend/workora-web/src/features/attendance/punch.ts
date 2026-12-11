import { AttendanceMessages as Msg } from './messages';

/** How a check-in or check-out time was made (FR-17.1, FR-17.6); matches the API's PunchMethod. */
export const PunchMethod = { Web: 1, Device: 2, Manual: 3, Correction: 4, Import: 5, Qr: 6 } as const;
export type PunchMethodCode = (typeof PunchMethod)[keyof typeof PunchMethod];

/** Where and how each time of a day was made. Older records have none of it. */
export interface PunchFields {
  checkInMethod?: PunchMethodCode | null;
  checkOutMethod?: PunchMethodCode | null;
  checkInLatitude?: number | null;
  checkInLongitude?: number | null;
  checkInDistanceMeters?: number | null;
  checkOutLatitude?: number | null;
  checkOutLongitude?: number | null;
  checkOutDistanceMeters?: number | null;
  hasCheckInSelfie?: boolean;
  hasCheckOutSelfie?: boolean;
}

/** One side (in or out) of a day. */
export interface PunchSide {
  method: PunchMethodCode | null;
  latitude: number | null;
  longitude: number | null;
  distance: number | null;
  hasSelfie: boolean;
}

export type Side = 'in' | 'out';

export function sideOf(r: PunchFields, side: Side): PunchSide {
  return side === 'in'
    ? { method: r.checkInMethod ?? null, latitude: r.checkInLatitude ?? null, longitude: r.checkInLongitude ?? null, distance: r.checkInDistanceMeters ?? null, hasSelfie: !!r.hasCheckInSelfie }
    : { method: r.checkOutMethod ?? null, latitude: r.checkOutLatitude ?? null, longitude: r.checkOutLongitude ?? null, distance: r.checkOutDistanceMeters ?? null, hasSelfie: !!r.hasCheckOutSelfie };
}

const labels: Record<PunchMethodCode, string> = {
  [PunchMethod.Web]: Msg.MethodWeb,
  [PunchMethod.Device]: Msg.MethodDevice,
  [PunchMethod.Manual]: Msg.MethodManual,
  [PunchMethod.Correction]: Msg.MethodCorrection,
  [PunchMethod.Import]: Msg.MethodImport,
  [PunchMethod.Qr]: Msg.MethodQr,
};

/** A short word for how the time was made, or null when it is not known. */
export const punchMethodLabel = (m: PunchMethodCode | null | undefined): string | null => (m ? labels[m] ?? null : null);

/** "45 m" or "2.3 km". */
export function distanceText(meters: number | null | undefined): string | null {
  if (meters == null) return null;
  return meters < 1000 ? `${meters} m` : `${(meters / 1000).toFixed(1)} km`;
}

/** A map of the point, opened in a new tab. */
export const mapLink = (latitude: number, longitude: number) =>
  `https://www.openstreetmap.org/?mlat=${latitude}&mlon=${longitude}#map=18/${latitude}/${longitude}`;

/** What the employee's company asks for with a check-in. */
export interface CheckInOptions {
  location: boolean;
  selfie: boolean;
  branchName: string | null;
  branchHasLocation: boolean;
  radiusMeters: number | null;
}

/** The line under the check-in buttons saying what is taken, or null when nothing is. */
export function captureNote(o: CheckInOptions | undefined): string | null {
  if (!o || (!o.location && !o.selfie)) return null;
  const what = o.location && o.selfie ? Msg.TakesLocationAndSelfie : o.location ? Msg.TakesLocation : Msg.TakesSelfie;
  return o.location && o.radiusMeters && o.branchName ? `${what} ${Msg.WithinRadius(o.radiusMeters, o.branchName)}` : what;
}
