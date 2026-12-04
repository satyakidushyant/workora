import { describe, expect, it } from 'vitest';
import { duration, formatKm, locationError, mapLink, seenAgo, sketch } from './format';
import { FieldMessages } from './messages';
import type { FieldPoint } from './types';

describe('formatKm', () => {
  it('keeps one decimal unless whole', () => {
    expect(formatKm(3.44)).toBe('3.4 km');
    expect(formatKm(0)).toBe('0 km');
    expect(formatKm(12.96)).toBe('13 km');
  });
});

describe('duration', () => {
  it('reads minutes and hours', () => {
    expect(duration('2027-03-01T10:00:00Z', '2027-03-01T10:45:00Z')).toBe('45 min');
    expect(duration('2027-03-01T10:00:00Z', '2027-03-01T11:20:00Z')).toBe('1 h 20 min');
    expect(duration('2027-03-01T10:00:00Z', '2027-03-01T12:00:00Z')).toBe('2 h');
  });
});

describe('seenAgo', () => {
  const now = new Date('2027-03-01T10:00:00Z');
  it('reads recent times', () => {
    expect(seenAgo('2027-03-01T09:59:40Z', now)).toBe('just now');
    expect(seenAgo('2027-03-01T09:55:00Z', now)).toBe('5 min ago');
    expect(seenAgo('2027-03-01T07:00:00Z', now)).toBe('3 h ago');
  });
});

describe('sketch', () => {
  const p = (latitude: number, longitude: number, kind: 1 | 2 | 3 = 1): FieldPoint => ({ latitude, longitude, at: '2027-03-01T10:00:00Z', kind });
  it('keeps north up and fits the box', () => {
    const s = sketch([p(18.52, 73.85), p(18.54, 73.85, 2)], 200, 100, 10);
    expect(s[0]?.y).toBe(90);
    expect(s[1]?.y).toBe(10);
    expect(s[0]?.x).toBe(s[1]?.x);
    expect(s[1]?.kind).toBe(2);
  });
  it('puts one point in the middle', () => {
    expect(sketch([p(18.52, 73.85)], 200, 100)).toEqual([{ x: 100, y: 50, kind: 1 }]);
    expect(sketch([], 200, 100)).toEqual([]);
  });
});

describe('links and errors', () => {
  it('builds a map link and reads location errors', () => {
    expect(mapLink(18.5, 73.8)).toContain('mlat=18.5&mlon=73.8');
    expect(locationError(1)).toBe(FieldMessages.LocationDenied);
    expect(locationError('unsupported')).toBe(FieldMessages.LocationUnsupported);
  });
});
