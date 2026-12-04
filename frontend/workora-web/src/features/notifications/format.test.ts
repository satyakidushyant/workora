import { describe, expect, it } from 'vitest';
import { badgeText, safeLink, timeAgo } from './format';

describe('timeAgo', () => {
  const now = new Date('2026-12-04T12:00:00Z');
  it('reads as minutes, hours and days, then a date', () => {
    expect(timeAgo('2026-12-04T11:59:40Z', now)).toBe('just now');
    expect(timeAgo('2026-12-04T11:55:00Z', now)).toBe('5 min ago');
    expect(timeAgo('2026-12-04T11:00:00Z', now)).toBe('1 hour ago');
    expect(timeAgo('2026-12-03T10:00:00Z', now)).toBe('yesterday');
    expect(timeAgo('2026-12-01T12:00:00Z', now)).toBe('3 days ago');
    expect(timeAgo('2026-11-20T12:00:00Z', now)).toBe('20 Nov 2026');
  });
});

describe('safeLink', () => {
  it('follows only links inside the portal', () => {
    expect(safeLink('/app/leave/my')).toBe('/app/leave/my');
    expect(safeLink('/app')).toBe('/app');
    expect(safeLink('/application')).toBeNull();
    expect(safeLink('https://example.com/app/x')).toBeNull();
    expect(safeLink('//example.com')).toBeNull();
    expect(safeLink(null)).toBeNull();
  });
});

describe('badgeText', () => {
  it('hides zero and caps at 99+', () => {
    expect(badgeText(0)).toBeNull();
    expect(badgeText(7)).toBe('7');
    expect(badgeText(120)).toBe('99+');
  });
});
