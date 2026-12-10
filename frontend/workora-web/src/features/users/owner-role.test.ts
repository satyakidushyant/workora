import { describe, expect, it } from 'vitest';
import { canChangeOwnerRole } from './owner-role';

describe('who can give or take away the owner role', () => {
  it('the owner and platform support can', () => {
    expect(canChangeOwnerRole(['TenantAdmin'])).toBe(true);
    expect(canChangeOwnerRole(['SuperAdmin'])).toBe(true);
  });

  it('an HR admin or anyone else cannot', () => {
    expect(canChangeOwnerRole(['HRAdmin'])).toBe(false);
    expect(canChangeOwnerRole(['HRAdmin', 'Manager'])).toBe(false);
    expect(canChangeOwnerRole(undefined)).toBe(false);
  });
});
