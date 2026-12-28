import { describe, expect, it } from 'vitest';
import { feedbackSchema, nominateSchema, outcomeSchema, programSchema, reasonSchema } from './training.schema';

describe('training schemas', () => {
  const program = {
    title: 'Excel for analysts', description: '', category: 1, mode: 1, trainerName: 'Asha R', location: '',
    startDate: '2026-12-10', endDate: '2026-12-11', capacity: '', allowSelfEnrol: true,
  };

  it('checks a program', () => {
    expect(programSchema.safeParse(program).success).toBe(true);
    expect(programSchema.safeParse({ ...program, capacity: '20' }).success).toBe(true);
    expect(programSchema.safeParse({ ...program, title: '  ' }).success).toBe(false);
    expect(programSchema.safeParse({ ...program, trainerName: '' }).success).toBe(false);
    expect(programSchema.safeParse({ ...program, category: 0 }).success).toBe(false);
    expect(programSchema.safeParse({ ...program, startDate: '' }).success).toBe(false);
  });

  it('checks the dates and seats', () => {
    expect(programSchema.safeParse({ ...program, endDate: '2026-12-09' }).success).toBe(false);
    expect(programSchema.safeParse({ ...program, endDate: '2027-12-10' }).success).toBe(true);
    expect(programSchema.safeParse({ ...program, endDate: '2027-12-11' }).success).toBe(false);
    expect(programSchema.safeParse({ ...program, capacity: '0' }).success).toBe(false);
    expect(programSchema.safeParse({ ...program, capacity: '1001' }).success).toBe(false);
    expect(programSchema.safeParse({ ...program, capacity: '2.5' }).success).toBe(false);
  });

  it('needs someone to nominate', () => {
    expect(nominateSchema.safeParse({ employeeIds: ['4b3dc240-2f7f-4788-8f5c-1805306d17f3'], departmentId: '' }).success).toBe(true);
    expect(nominateSchema.safeParse({ employeeIds: [], departmentId: '00000000-0000-0000-0000-000000000002' }).success).toBe(true);
    expect(nominateSchema.safeParse({ employeeIds: [], departmentId: '' }).success).toBe(false);
  });

  it('checks an outcome and feedback', () => {
    expect(outcomeSchema.safeParse({ completed: true, score: '' }).success).toBe(true);
    expect(outcomeSchema.safeParse({ completed: true, score: '88' }).success).toBe(true);
    expect(outcomeSchema.safeParse({ completed: true, score: '101' }).success).toBe(false);
    expect(outcomeSchema.safeParse({ completed: true, score: '-1' }).success).toBe(false);
    expect(feedbackSchema.safeParse({ rating: 4, comment: '' }).success).toBe(true);
    expect(feedbackSchema.safeParse({ rating: 0, comment: '' }).success).toBe(false);
    expect(feedbackSchema.safeParse({ rating: 6, comment: '' }).success).toBe(false);
    expect(reasonSchema.safeParse({ reason: ' ' }).success).toBe(false);
  });
});
