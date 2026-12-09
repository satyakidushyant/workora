import { describe, expect, it } from 'vitest';
import { roleTone, staffActions, staffName } from './format';
import { inviteStaffSchema } from './schemas/staff.schema';

describe('staff format', () => {
  it('colours SuperAdmin apart from the other roles', () => {
    expect(roleTone('SuperAdmin')).toBe('danger');
    expect(roleTone('PlatformSupport')).toBe('info');
    expect(roleTone('PlatformBilling')).toBe('neutral');
  });

  it('falls back to the email when there is no name', () => {
    expect(staffName({ firstName: 'Priya', lastName: 'Nair', email: 'p@w.test' })).toBe('Priya Nair');
    expect(staffName({ firstName: ' ', lastName: '', email: 'p@w.test' })).toBe('p@w.test');
  });

  it('offers nothing on your own account and only activation on a deactivated one', () => {
    expect(staffActions({ isYou: true, isActive: true })).toEqual([]);
    expect(staffActions({ isYou: false, isActive: true })).toEqual(['role', 'resend', 'deactivate']);
    expect(staffActions({ isYou: false, isActive: false })).toEqual(['activate']);
  });

  it('accepts only the three platform roles', () => {
    const base = { email: 'a@w.test', firstName: 'A', lastName: 'B' };
    expect(inviteStaffSchema.safeParse({ ...base, role: 'PlatformSupport' }).success).toBe(true);
    expect(inviteStaffSchema.safeParse({ ...base, role: 'TenantAdmin' }).success).toBe(false);
    expect(inviteStaffSchema.safeParse({ ...base, email: 'nope', role: 'SuperAdmin' }).success).toBe(false);
  });
});
