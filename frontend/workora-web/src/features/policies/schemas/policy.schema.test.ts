import { describe, expect, it } from 'vitest';
import { draftSchema, policySchema } from './policy.schema';

describe('policy schemas', () => {
  const policy = { title: 'Leave policy', category: 2, summary: '', requiresAcknowledgment: true, content: 'Twenty days a year.' };

  it('checks the details', () => {
    expect(policySchema.safeParse(policy).success).toBe(true);
    expect(policySchema.safeParse({ ...policy, content: '' }).success).toBe(true);
    expect(policySchema.safeParse({ ...policy, title: '  ' }).success).toBe(false);
    expect(policySchema.safeParse({ ...policy, category: 0 }).success).toBe(false);
    expect(policySchema.safeParse({ ...policy, category: 9 }).success).toBe(false);
    expect(policySchema.safeParse({ ...policy, summary: 'x'.repeat(1001) }).success).toBe(false);
  });

  it('checks the draft', () => {
    expect(draftSchema.safeParse({ content: 'Text', changeNote: '', effectiveDate: '' }).success).toBe(true);
    expect(draftSchema.safeParse({ content: '', changeNote: 'x'.repeat(1001), effectiveDate: '' }).success).toBe(false);
  });
});
