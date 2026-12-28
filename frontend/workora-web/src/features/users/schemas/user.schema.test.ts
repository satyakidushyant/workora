import { describe, expect, it } from 'vitest';
import { createUserSchema, editUserSchema } from './user.schema';

const login = { firstName: 'Asha', lastName: 'Rao', email: 'asha@globex.test', password: 'Secret123!x', roleId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3' };

describe('user forms and the linked employee', () => {
  it('adds a user with or without an employee', () => {
    expect(createUserSchema.safeParse(login).success).toBe(true);
    const linked = createUserSchema.safeParse({ ...login, employeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3' });
    expect(linked.success && linked.data.employeeId).toBe('4b3dc240-2f7f-4788-8f5c-1805306d17f3');
  });

  it('keeps, changes or clears the link on the user page', () => {
    expect(editUserSchema.safeParse({ firstName: 'Asha', lastName: 'Rao', employeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3' }).success).toBe(true);
    expect(editUserSchema.safeParse({ firstName: 'Asha', lastName: 'Rao', employeeId: null }).success).toBe(true);
    expect(editUserSchema.safeParse({ firstName: 'Asha', lastName: 'Rao', employeeId: '' }).success).toBe(false);
  });
});
