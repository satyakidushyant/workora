import { describe, expect, it } from 'vitest';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { MY_REQUESTS, visibleRequests } from './my-requests';

const none = { leave: 0, expenses: 0, loans: 0, overtime: 0, corrections: 0, declarations: 0, total: 0 };

describe('my requests', () => {
  it('lists every kind when every module is on', () => {
    expect(visibleRequests(none, () => true)).toHaveLength(MY_REQUESTS.length);
  });

  it('hides kinds whose module is off unless something is waiting', () => {
    const onlyLeave = (code: string) => code === ModuleCodes.LeaveManagement;
    expect(visibleRequests(none, onlyLeave).map((r) => r.key)).toEqual(['leave']);
    expect(visibleRequests({ ...none, loans: 1, total: 1 }, onlyLeave).map((r) => r.key)).toEqual(['leave', 'loans']);
  });

  it('links each kind to the employee\'s own list', () => {
    expect(MY_REQUESTS.every((r) => r.href.startsWith('/app/my/') || r.href === '/app/leave/my')).toBe(true);
  });
});
