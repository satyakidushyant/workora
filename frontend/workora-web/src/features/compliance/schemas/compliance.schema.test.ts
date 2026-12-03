import { describe, expect, it } from 'vitest';
import { declarationSchema, rejectSchema, statutoryIdsSchema, toStatutoryIds } from './compliance.schema';

describe('statutory ids', () => {
  it('accepts blanks and valid numbers', () => {
    expect(statutoryIdsSchema.safeParse({ pan: '', uan: '', esicNumber: '' }).success).toBe(true);
    expect(statutoryIdsSchema.safeParse({ pan: 'abcde 1234f', uan: '100000000001', esicNumber: '1234567890' }).success).toBe(true);
  });

  it('rejects malformed numbers', () => {
    const r = statutoryIdsSchema.safeParse({ pan: 'ABCD1234F', uan: '123', esicNumber: '123456789012' });
    expect(r.success).toBe(false);
    expect(r.error?.issues.map((i) => i.path[0]).sort()).toEqual(['esicNumber', 'pan', 'uan']);
  });

  it('normalises like the server', () => {
    expect(toStatutoryIds({ pan: ' abcde1234f ', uan: '', esicNumber: undefined })).toEqual({ pan: 'ABCDE1234F', uan: null, esicNumber: null });
  });
});

describe('declarations', () => {
  const ok = { regime: 1 as const, section80C: 150000, section80D: 25000, rentPaidAnnual: 240000, homeLoanInterest: 0, otherDeductions: 0 };

  it('accepts amounts within the limits', () => {
    expect(declarationSchema.safeParse(ok).success).toBe(true);
  });

  it('enforces section limits', () => {
    expect(declarationSchema.safeParse({ ...ok, section80C: 150001 }).success).toBe(false);
    expect(declarationSchema.safeParse({ ...ok, homeLoanInterest: 200001 }).success).toBe(false);
    expect(declarationSchema.safeParse({ ...ok, section80D: -1 }).success).toBe(false);
  });

  it('needs a comment to send back', () => {
    expect(rejectSchema.safeParse({ comments: '  ' }).success).toBe(false);
    expect(rejectSchema.safeParse({ comments: 'Attach rent receipts' }).success).toBe(true);
  });
});
