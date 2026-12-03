import { describe, expect, it } from 'vitest';
import { historyChanges } from './history';
import type { EmploymentHistory } from './types';

const entry = (over: Partial<EmploymentHistory>): EmploymentHistory => ({
  id: 1, effectiveDate: '2026-12-01', eventType: 'Transfer', notes: null,
  previousDepartmentId: 1, newDepartmentId: 1, previousDesignationId: 10, newDesignationId: 10, previousBranchId: 5, newBranchId: 5, ...over,
});
const names = {
  departments: [{ id: 1, uuid: 'a', name: 'Engineering' }, { id: 2, uuid: 'b', name: 'Sales' }],
  designations: [{ id: 10, uuid: 'c', name: 'Engineer' }, { id: 11, uuid: 'd', name: 'Senior Engineer' }],
  branches: [{ id: 5, uuid: 'e', name: 'Pune' }],
};

describe('historyChanges', () => {
  it('lists only what changed, by name', () => {
    expect(historyChanges(entry({ newDepartmentId: 2, newDesignationId: 11 }), names)).toEqual([
      'Department: Engineering → Sales',
      'Designation: Engineer → Senior Engineer',
    ]);
  });

  it('returns nothing for an entry without placement changes (termination)', () => {
    expect(historyChanges(entry({ eventType: 'Termination' }), names)).toEqual([]);
  });

  it('falls back to the id when a record is no longer listed', () => {
    expect(historyChanges(entry({ newBranchId: 9 }), names)).toEqual(['Branch: Pune → #9']);
  });
});
