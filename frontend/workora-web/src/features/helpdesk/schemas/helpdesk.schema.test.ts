import { describe, expect, it } from 'vitest';
import { assignSchema, reopenSchema, replySchema, resolveSchema, ticketSchema } from './helpdesk.schema';

describe('helpdesk schemas', () => {
  it('needs a category, a subject and a description', () => {
    const ok = { category: 1, priority: 2, subject: 'Missing payslip', description: 'January is not there' };
    expect(ticketSchema.safeParse(ok).success).toBe(true);
    expect(ticketSchema.safeParse({ ...ok, category: 0 }).success).toBe(false);
    expect(ticketSchema.safeParse({ ...ok, subject: '  ' }).success).toBe(false);
    expect(ticketSchema.safeParse({ ...ok, description: '' }).success).toBe(false);
    expect(ticketSchema.safeParse({ ...ok, subject: 'x'.repeat(201) }).success).toBe(false);
  });

  it('needs words in replies, resolutions and reopen reasons', () => {
    expect(replySchema.safeParse({ body: ' ', internal: false }).success).toBe(false);
    expect(replySchema.safeParse({ body: 'Checking', internal: true }).success).toBe(true);
    expect(resolveSchema.safeParse({ comment: '' }).success).toBe(false);
    expect(reopenSchema.safeParse({ comment: 'Still broken' }).success).toBe(true);
    expect(assignSchema.safeParse({ assigneeId: undefined }).success).toBe(false);
    expect(assignSchema.safeParse({ assigneeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3' }).success).toBe(true);
  });
});
