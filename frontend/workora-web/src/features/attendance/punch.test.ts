import { describe, expect, it } from 'vitest';
import { captureNote, distanceText, mapLink, PunchMethod, punchMethodLabel, sideOf } from './punch';

describe('punch details', () => {
  it('names how a time was made', () => {
    expect(punchMethodLabel(PunchMethod.Web)).toBe('Web');
    expect(punchMethodLabel(PunchMethod.Device)).toBe('Device');
    expect(punchMethodLabel(null)).toBeNull();
  });

  it('writes distances in metres, then kilometres', () => {
    expect(distanceText(45)).toBe('45 m');
    expect(distanceText(999)).toBe('999 m');
    expect(distanceText(2345)).toBe('2.3 km');
    expect(distanceText(null)).toBeNull();
  });

  it('picks the side of a day', () => {
    const row = { checkInMethod: PunchMethod.Web, checkInLatitude: 12.97, checkInLongitude: 77.59, checkInDistanceMeters: 40, hasCheckInSelfie: true, checkOutMethod: PunchMethod.Device };
    expect(sideOf(row, 'in')).toEqual({ method: 1, latitude: 12.97, longitude: 77.59, distance: 40, hasSelfie: true });
    expect(sideOf(row, 'out')).toEqual({ method: 2, latitude: null, longitude: null, distance: null, hasSelfie: false });
    expect(sideOf({}, 'in').method).toBeNull();
  });

  it('links to a map of the point', () => {
    expect(mapLink(12.5, 77.25)).toBe('https://www.openstreetmap.org/?mlat=12.5&mlon=77.25#map=18/12.5/77.25');
  });

  it('says what a check-in takes', () => {
    expect(captureNote(undefined)).toBeNull();
    expect(captureNote({ location: false, selfie: false, branchName: null, branchHasLocation: false, radiusMeters: null })).toBeNull();
    expect(captureNote({ location: true, selfie: true, branchName: 'Pune', branchHasLocation: true, radiusMeters: 200 }))
      .toBe('Your location and a selfie are taken with each check-in and check-out. Be within 200 m of Pune.');
    expect(captureNote({ location: false, selfie: true, branchName: 'Pune', branchHasLocation: true, radiusMeters: 200 }))
      .toBe('A selfie is taken with each check-in and check-out.');
  });
});
