import { describe, expect, it } from 'vitest';
import { experience, fromLocalInput, isActiveStage, linkExpiry, money, salaryRange, stageTone, toLocalInput } from './format';

describe('recruitment format', () => {
  it('writes salary ranges', () => {
    expect(salaryRange(null, null)).toBe('Not stated');
    expect(salaryRange(800000, 1400000)).toBe('8,00,000 – 14,00,000');
    expect(salaryRange(0, 500000)).toBe('Up to 5,00,000');
    expect(salaryRange(300000, null)).toBe('From 3,00,000');
    expect(salaryRange(600000, 600000)).toBe('6,00,000');
  });

  it('writes experience', () => {
    expect(experience({ experienceYearsMin: 0, experienceYearsMax: 0 })).toBe('Fresher');
    expect(experience({ experienceYearsMin: 1, experienceYearsMax: 1 })).toBe('1 year');
    expect(experience({ experienceYearsMin: 2, experienceYearsMax: 5 })).toBe('2–5 years');
  });

  it('formats money in the offer currency', () => {
    expect(money(1200000)).toBe('₹12,00,000');
    expect(money(5000, 'USD')).toBe('$5,000');
  });

  it('round-trips datetime-local values', () => {
    const local = '2026-12-08T10:30';
    expect(toLocalInput(fromLocalInput(local))).toBe(local);
  });

  it('says when the offer link expires', () => {
    const now = Date.parse('2026-12-03T12:00:00Z');
    expect(linkExpiry(null, now)).toBeNull();
    expect(linkExpiry('2026-12-03T11:00:00Z', now)).toBe('Link expired');
    expect(linkExpiry('2026-12-03T14:00:00Z', now)).toBe('Link expires today');
    expect(linkExpiry('2026-12-10T11:59:00Z', now)).toBe('Link expires in 7 days');
    expect(linkExpiry('2026-12-10T12:00:00Z', now)).toBe('Link expires in 7 days');
  });

  it('knows who is still in the running', () => {
    expect(isActiveStage(4)).toBe(true);
    expect(isActiveStage(5)).toBe(false);
    expect(stageTone(5)).toBe('success');
    expect(stageTone(6)).toBe('danger');
  });
});
