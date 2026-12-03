import { describe, expect, it } from 'vitest';
import { ApiError } from '@workora/shared/lib/api-error';
import { roleErrorMessage } from '@/features/roles/messages';
import { userErrorMessage } from './messages';

describe('error messages', () => {
  it('explains tenancy error codes', () => {
    expect(userErrorMessage(new ApiError('x', 409, 'LAST_TENANT_ADMIN'))).toMatch(/last organization admin/);
    expect(userErrorMessage(new ApiError('x', 403, 'COMPANY_ACCESS_DENIED'))).toMatch(/companies you can use/);
    expect(roleErrorMessage(new ApiError('x', 403, 'ROLE_NOT_EDITABLE'))).toMatch(/Clone the role/);
    expect(roleErrorMessage(new ApiError('x', 403, 'PERMISSION_NOT_ASSIGNABLE'))).toMatch(/reserved/);
  });

  it('falls back to the server message', () => {
    expect(userErrorMessage(new ApiError('Email already exists.', 400))).toBe('Email already exists.');
  });
});
