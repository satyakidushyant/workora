import { describe, expect, it } from 'vitest';
import { checklistItemSchema, documentProblem, extraItemSchema, maxDocumentBytes, reasonSchema, startSchema } from './onboarding.schema';

describe('onboarding schemas', () => {
  const item = { title: 'Hand in your PAN card', description: '', owner: 5, isMandatory: true, dueDays: 0, documentType: 2 };

  it('checks a checklist item', () => {
    expect(checklistItemSchema.safeParse(item).success).toBe(true);
    expect(checklistItemSchema.safeParse({ ...item, documentType: 0 }).success).toBe(true);
    expect(checklistItemSchema.safeParse({ ...item, title: '  ' }).success).toBe(false);
    expect(checklistItemSchema.safeParse({ ...item, owner: 0 }).success).toBe(false);
    expect(checklistItemSchema.safeParse({ ...item, dueDays: -31 }).success).toBe(false);
    expect(checklistItemSchema.safeParse({ ...item, dueDays: 91 }).success).toBe(false);
    expect(checklistItemSchema.safeParse({ ...item, dueDays: 1.5 }).success).toBe(false);
    expect(checklistItemSchema.safeParse({ ...item, dueDays: Number.NaN }).success).toBe(false);
  });

  it('needs a due date on an extra item', () => {
    const extra = { title: item.title, description: '', owner: 5, isMandatory: true, documentType: 2 };
    expect(extraItemSchema.safeParse({ ...extra, dueDate: '2026-12-10' }).success).toBe(true);
    expect(extraItemSchema.safeParse({ ...extra, dueDate: '' }).success).toBe(false);
  });

  it('needs the new joiner to start, the date is optional', () => {
    expect(startSchema.safeParse({ employeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', startDate: '' }).success).toBe(true);
    expect(startSchema.safeParse({ employeeId: '', startDate: '' }).success).toBe(false);
    expect(startSchema.safeParse({ startDate: '2026-12-10' }).success).toBe(false);
  });

  it('needs a reason', () => {
    expect(reasonSchema.safeParse({ reason: 'Blurred photo' }).success).toBe(true);
    expect(reasonSchema.safeParse({ reason: '   ' }).success).toBe(false);
  });

  it('checks a document before upload', () => {
    expect(documentProblem(null)).not.toBeNull();
    expect(documentProblem({ name: 'pan.pdf', size: 1000 })).toBeNull();
    expect(documentProblem({ name: 'PHOTO.JPG', size: 1000 })).toBeNull();
    expect(documentProblem({ name: 'pan.exe', size: 1000 })).not.toBeNull();
    expect(documentProblem({ name: 'pan', size: 1000 })).not.toBeNull();
    expect(documentProblem({ name: 'pan.pdf', size: maxDocumentBytes + 1 })).not.toBeNull();
  });
});
