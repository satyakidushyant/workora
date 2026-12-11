import { describe, expect, it } from 'vitest';
import { ago, isMobile, sortSessions, type UserSession } from './sessions';

const s = (o: Partial<UserSession>): UserSession => ({ id: 'u', createdByIp: null, createdByUserAgent: null, device: 'Chrome on Windows',
  signedInAt: '2026-12-01T00:00:00Z', lastActiveAt: '2026-12-01T00:00:00Z', expiresAt: '2026-12-30T00:00:00Z', isCurrent: false, ...o });

describe('sessions', () => {
  const now = new Date('2026-12-11T12:00:00Z');
  it('says how long ago', () => {
    expect(ago('2026-12-11T11:59:40Z', now)).toBe('just now');
    expect(ago('2026-12-11T11:55:00Z', now)).toBe('5 min ago');
    expect(ago('2026-12-11T09:00:00Z', now)).toBe('3 h ago');
    expect(ago('2026-12-10T12:00:00Z', now)).toBe('1 day ago');
    expect(ago('2026-11-01T12:00:00Z', now)).toMatch(/2026/);
  });
  it('puts this device first, then the latest', () => {
    const list = sortSessions([s({ id: 'a', lastActiveAt: '2026-12-11T10:00:00Z' }), s({ id: 'b', isCurrent: true }), s({ id: 'c', lastActiveAt: '2026-12-11T11:00:00Z' })]);
    expect(list.map((x) => x.id)).toEqual(['b', 'c', 'a']);
  });
  it('spots phones', () => {
    expect(isMobile(s({ device: 'Safari on iPhone' }))).toBe(true);
    expect(isMobile(s({}))).toBe(false);
  });
});
