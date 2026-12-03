import { describe, expect, it } from 'vitest';
import { cycleSchema, goalSchema, progressSchema, ratingSchema } from './performance.schema';

describe('performance schemas', () => {
  it('checks cycle dates', () => {
    const ok = { name: 'H2 2026', periodStart: '2026-07-01', periodEnd: '2026-12-31', dueDate: '2027-01-15' };
    expect(cycleSchema.safeParse(ok).success).toBe(true);
    expect(cycleSchema.safeParse({ ...ok, periodEnd: '2026-06-30' }).success).toBe(false);
    expect(cycleSchema.safeParse({ ...ok, dueDate: '2026-06-01' }).success).toBe(false);
  });

  it('needs comments with self and manager ratings only', () => {
    expect(ratingSchema(true).safeParse({ rating: 4, comments: '' }).success).toBe(false);
    expect(ratingSchema(true).safeParse({ rating: 4, comments: 'Good year' }).success).toBe(true);
    expect(ratingSchema(false).safeParse({ rating: 3, comments: '' }).success).toBe(true);
    expect(ratingSchema(false).safeParse({ rating: 6 }).success).toBe(false);
  });

  it('checks goals and progress', () => {
    expect(goalSchema.safeParse({ title: 'Learn Go', targetDate: '2027-03-31' }).success).toBe(true);
    expect(goalSchema.safeParse({ title: '', targetDate: '2027-03-31' }).success).toBe(false);
    expect(progressSchema.safeParse({ progress: 100 }).success).toBe(true);
    expect(progressSchema.safeParse({ progress: 101 }).success).toBe(false);
    expect(progressSchema.safeParse({ progress: 12.5 }).success).toBe(false);
  });
});
