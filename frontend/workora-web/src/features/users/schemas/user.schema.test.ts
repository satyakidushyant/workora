import { describe, expect, it } from 'vitest';
import { createUserSchema, editUserSchema } from './user.schema';

const login = { firstName: 'Asha', lastName: 'Rao', email: 'asha@globex.test', password: 'Secret123!x', roleId: 3 };

describe('user forms and the linked employee', () => {
  it('adds a user with or without an employee', () => {
    expect(createUserSchema.safeParse(login).success).toBe(true);
    const linked = createUserSchema.safeParse({ ...login, employeeId: 12 });
    expect(linked.success && linked.data.employeeId).toBe(12);
  });

  it('keeps, changes or clears the link on the user page', () => {
    expect(editUserSchema.safeParse({ firstName: 'Asha', lastName: 'Rao', employeeId: 12 }).success).toBe(true);
    expect(editUserSchema.safeParse({ firstName: 'Asha', lastName: 'Rao', employeeId: null }).success).toBe(true);
    expect(editUserSchema.safeParse({ firstName: 'Asha', lastName: 'Rao', employeeId: 0 }).success).toBe(false);
  });
});
