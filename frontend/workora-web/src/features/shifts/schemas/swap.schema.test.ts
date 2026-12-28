import { describe, expect, it } from 'vitest';
import { swapNoteSchema, swapSchema } from './swap.schema';

describe('swap schema', () => {
  it('needs a day, a colleague and a reason', () => {
    const r = swapSchema.safeParse({ swapDate: '', colleagueId: '', reason: ' ' });
    expect(r.success).toBe(false);
    expect(r.success ? [] : r.error.issues.map((i) => i.path[0])).toEqual(['swapDate', 'colleagueId', 'reason']);
    expect(swapSchema.safeParse({ swapDate: '2027-03-10', colleagueId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', reason: 'Exam' }).success).toBe(true);
  });

  it('keeps notes short', () => {
    expect(swapNoteSchema.safeParse({ note: 'x'.repeat(501) }).success).toBe(false);
    expect(swapNoteSchema.safeParse({ note: '' }).success).toBe(true);
  });
});
