import { describe, expect, it } from 'vitest';
import { correctionSchema, passwordSchema, profileSchema } from './my.schema';

describe('self-service schemas', () => {
  it('needs at least one corrected time, and out after in', () => {
    expect(correctionSchema.safeParse({ checkIn: '', checkOut: '', outNextDay: false, reason: 'x' }).success).toBe(false);
    expect(correctionSchema.safeParse({ checkIn: '09:00', checkOut: '08:00', outNextDay: false, reason: 'x' }).success).toBe(false);
    expect(correctionSchema.safeParse({ checkIn: '22:00', checkOut: '06:00', outNextDay: true, reason: 'x' }).success).toBe(true);
    expect(correctionSchema.safeParse({ checkIn: '', checkOut: '18:30', outNextDay: false, reason: 'Forgot' }).success).toBe(true);
  });

  it('checks phone numbers but allows clearing them', () => {
    expect(profileSchema.safeParse({ phone: '+91 98765 43210', address: '' }).success).toBe(true);
    expect(profileSchema.safeParse({ phone: '', address: '' }).success).toBe(true);
    expect(profileSchema.safeParse({ phone: 'call me', address: '' }).success).toBe(false);
  });

  it('matches the server password rules', () => {
    const ok = { oldPassword: 'Old@12345', newPassword: 'New@12345', confirm: 'New@12345' };
    expect(passwordSchema.safeParse(ok).success).toBe(true);
    expect(passwordSchema.safeParse({ ...ok, newPassword: 'newpass12', confirm: 'newpass12' }).success).toBe(false);
    expect(passwordSchema.safeParse({ ...ok, confirm: 'Other@123' }).success).toBe(false);
    expect(passwordSchema.safeParse({ ...ok, newPassword: 'Old@12345', confirm: 'Old@12345' }).success).toBe(false);
  });
});
