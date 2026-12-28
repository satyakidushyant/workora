import { describe, expect, it } from 'vitest';
import { canChangeFiles, duration, formatKm, indiaDay, locationError, mapLink, monthBefore, photoProblem, photosOf, photosProblem, seenAgo, signatureOf, sketch, splitMonth } from './format';
import { FieldMessages } from './messages';
import { FieldFileKind, type FieldPoint, type FieldVisitFile } from './types';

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

describe('visit photos', () => {
  const jpg = { name: 'a.jpg', size: 1000, type: 'image/jpeg' };
  it('takes JPG, PNG and WEBP up to 5 MB', () => {
    expect(photoProblem(jpg)).toBeNull();
    expect(photoProblem({ name: 'b.webp', size: 5 * 1024 * 1024, type: 'image/webp' })).toBeNull();
    expect(photoProblem({ name: 'big.png', size: 5 * 1024 * 1024 + 1, type: 'image/png' })).toBe(FieldMessages.PhotoTooLarge('big.png'));
    expect(photoProblem({ name: 'x.pdf', size: 10, type: 'application/pdf' })).toBe(FieldMessages.PhotoNotImage('x.pdf'));
  });
  it('allows at most five on a visit', () => {
    expect(photosProblem([jpg, jpg], 3)).toBeNull();
    expect(photosProblem([jpg, jpg, jpg], 3)).toBe(FieldMessages.TooManyPhotos);
    expect(photosProblem([jpg, { name: 'x.gif', size: 1, type: 'image/gif' }], 0)).toBe(FieldMessages.PhotoNotImage('x.gif'));
  });
});

describe('when the signature and photos may change', () => {
  const now = new Date('2027-03-01T06:00:00Z'); // 11:30 India time
  it('reads days on India time', () => {
    expect(indiaDay('2027-02-28T18:29:00Z')).toBe('2027-02-28');
    expect(indiaDay('2027-02-28T18:30:00Z')).toBe('2027-03-01');
  });
  it('is while open and on the day of the check-out', () => {
    expect(canChangeFiles({ isOpen: true, checkOutAt: null }, now)).toBe(true);
    expect(canChangeFiles({ isOpen: false, checkOutAt: '2027-02-28T19:00:00Z' }, now)).toBe(true);
    expect(canChangeFiles({ isOpen: false, checkOutAt: '2027-02-28T18:00:00Z' }, now)).toBe(false);
  });
  it('tells the signature from the photos', () => {
    const f = (id: string, kind: FieldVisitFile['kind']): FieldVisitFile =>
      ({ id, kind, contentType: 'image/png', sizeBytes: 1, signedBy: null, takenAt: '2027-03-01T06:00:00Z', latitude: null, longitude: null });
    const files = [f('a', FieldFileKind.Photo), f('b', FieldFileKind.Signature), f('c', FieldFileKind.Photo)];
    expect(signatureOf(files)?.id).toBe('b');
    expect(photosOf(files).map((x) => x.id)).toEqual(['a', 'c']);
    expect(signatureOf([])).toBeNull();
  });
});

describe('travel months', () => {
  it('splits a month input value', () => {
    expect(splitMonth('2026-11')).toEqual({ year: 2026, month: 11 });
  });
  it('steps back a month across the year', () => {
    expect(monthBefore('2026-12')).toBe('2026-11');
    expect(monthBefore('2027-01')).toBe('2026-12');
  });
});
