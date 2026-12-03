import { describe, expect, it } from 'vitest';
import { commentSchema, sendBackSchema, taskSchema } from './task.schema';

describe('task schemas', () => {
  it('needs a title and a due date', () => {
    expect(taskSchema.safeParse({ title: 'Write report', priority: 2, dueDate: '2026-12-10' }).success).toBe(true);
    expect(taskSchema.safeParse({ title: '  ', priority: 2, dueDate: '2026-12-10' }).success).toBe(false);
    expect(taskSchema.safeParse({ title: 'Write report', priority: 2, dueDate: '' }).success).toBe(false);
    expect(taskSchema.safeParse({ title: 'x'.repeat(201), priority: 2, dueDate: '2026-12-10' }).success).toBe(false);
  });

  it('needs words in a comment and a reason to send back', () => {
    expect(commentSchema.safeParse({ body: ' ' }).success).toBe(false);
    expect(commentSchema.safeParse({ body: 'Done, see the drive' }).success).toBe(true);
    expect(sendBackSchema.safeParse({ comment: '' }).success).toBe(false);
    expect(sendBackSchema.safeParse({ comment: 'Add the totals' }).success).toBe(true);
  });
});
