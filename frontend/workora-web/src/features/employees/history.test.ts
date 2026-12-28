import { describe, expect, it } from 'vitest';
import { historyChanges } from './history';
import type { EmploymentHistory } from './types';

const entry = (over: Partial<EmploymentHistory>): EmploymentHistory => ({
  id: 'h-1', effectiveDate: '2026-12-01', eventType: 'Transfer', notes: null,
  previousDepartmentId: 'd-1', newDepartmentId: 'd-1', previousDesignationId: 'g-10', newDesignationId: 'g-10', previousBranchId: 'b-5', newBranchId: 'b-5', ...over,
});
const names = {
  departments: [{ id: 'd-1', name: 'Engineering' }, { id: 'd-2', name: 'Sales' }],
  designations: [{ id: 'g-10', name: 'Engineer' }, { id: 'g-11', name: 'Senior Engineer' }],
  branches: [{ id: 'b-5', name: 'Pune' }],
};

describe('historyChanges', () => {
  it('lists only what changed, by name', () => {
    expect(historyChanges(entry({ newDepartmentId: 'd-2', newDesignationId: 'g-11' }), names)).toEqual([
      'Department: Engineering → Sales',
      'Designation: Engineer → Senior Engineer',
    ]);
  });

  it('returns nothing for an entry without placement changes (termination)', () => {
    expect(historyChanges(entry({ eventType: 'Termination' }), names)).toEqual([]);
  });

  it('does not show a uuid when a record is no longer listed', () => {
    expect(historyChanges(entry({ newBranchId: 'b-9' }), names)).toEqual(['Branch: Pune → a removed record']);
  });
});
