import { describe, expect, it } from 'vitest';
import { distanceMeters, metres, rangeCheck } from './punch';

const office = { branchLatitude: 23.0504, branchLongitude: 72.5126, radiusMeters: 100 };

describe('office range', () => {
  it('measures distance', () => {
    expect(distanceMeters(23.0504, 72.5126, 23.0504, 72.5126)).toBe(0);
    expect(distanceMeters(23.0504, 72.5126, 23.0513, 72.5126)).toBeGreaterThan(95);
    expect(metres(46)).toBe('46 m');
    expect(metres(1234)).toBe('1.2 km');
  });
  it('judges like the server, forgiving GPS error up to 100 m', () => {
    expect(rangeCheck(office, { latitude: 23.0505, longitude: 72.5126, accuracy: 10 }).kind).toBe('inside');
    expect(rangeCheck(office, { latitude: 23.0530, longitude: 72.5126, accuracy: 10 }).kind).toBe('outside');
    // ~290 m away with ±200 m: only 100 m is forgiven.
    expect(rangeCheck(office, { latitude: 23.0530, longitude: 72.5126, accuracy: 200 }).kind).toBe('outside');
    expect(rangeCheck(office, { latitude: 23.0513, longitude: 72.5126, accuracy: 50 }).kind).toBe('inside');
  });
  it('says when it cannot judge', () => {
    expect(rangeCheck({ branchLatitude: null, branchLongitude: null, radiusMeters: null }, { latitude: 1, longitude: 1, accuracy: 5 }).kind).toBe('noPlace');
    expect(rangeCheck(office, { latitude: 23.05, longitude: 72.51, accuracy: 1500 }).kind).toBe('rough');
  });
});
