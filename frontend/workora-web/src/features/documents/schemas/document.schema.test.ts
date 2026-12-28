import { describe, expect, it } from 'vitest';
import { documentSchema, rejectSchema } from './document.schema';

describe('document schemas', () => {
  const doc = { owner: 'employee' as const, employeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', title: 'PAN card', category: 2, issueDate: '', expiryDate: '', isShared: false };

  it('checks the details', () => {
    expect(documentSchema.safeParse(doc).success).toBe(true);
    expect(documentSchema.safeParse({ ...doc, title: '  ' }).success).toBe(false);
    expect(documentSchema.safeParse({ ...doc, category: 0 }).success).toBe(false);
    expect(documentSchema.safeParse({ ...doc, category: 14 }).success).toBe(false);
  });

  it('needs an employee for an employee document only', () => {
    expect(documentSchema.safeParse({ ...doc, employeeId: null }).success).toBe(false);
    expect(documentSchema.safeParse({ ...doc, owner: 'company', employeeId: null, isShared: true }).success).toBe(true);
  });

  it('checks the dates', () => {
    expect(documentSchema.safeParse({ ...doc, issueDate: '2020-01-01', expiryDate: '2030-01-01' }).success).toBe(true);
    expect(documentSchema.safeParse({ ...doc, expiryDate: '2030-01-01' }).success).toBe(true);
    expect(documentSchema.safeParse({ ...doc, issueDate: '2020-01-02', expiryDate: '2020-01-01' }).success).toBe(false);
  });

  it('needs a reason to send back', () => {
    expect(rejectSchema.safeParse({ reason: 'Blurred photo' }).success).toBe(true);
    expect(rejectSchema.safeParse({ reason: ' ' }).success).toBe(false);
    expect(rejectSchema.safeParse({ reason: 'x'.repeat(501) }).success).toBe(false);
  });
});
