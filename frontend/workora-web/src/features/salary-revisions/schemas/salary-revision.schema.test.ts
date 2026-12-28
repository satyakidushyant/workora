import { describe, expect, it } from 'vitest';
import { proposeRevisionSchema } from './salary-revision.schema';

const ok = { employeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', kind: 1 as const, value: 10, effectiveFrom: '2026-07-01', reason: 'Annual increment', newStructureId: null };

describe('proposeRevisionSchema', () => {
  it('accepts a usual revision', () => {
    expect(proposeRevisionSchema.safeParse(ok).success).toBe(true);
    expect(proposeRevisionSchema.safeParse({ ...ok, kind: 2, value: -5000 }).success).toBe(true);
  });
  it('refuses a zero change, a percentage out of range, no reason and no date', () => {
    expect(proposeRevisionSchema.safeParse({ ...ok, value: 0 }).success).toBe(false);
    expect(proposeRevisionSchema.safeParse({ ...ok, value: 150 }).success).toBe(false);
    expect(proposeRevisionSchema.safeParse({ ...ok, kind: 2, value: 150 }).success).toBe(true);
    expect(proposeRevisionSchema.safeParse({ ...ok, reason: '  ' }).success).toBe(false);
    expect(proposeRevisionSchema.safeParse({ ...ok, effectiveFrom: '' }).success).toBe(false);
  });
});
