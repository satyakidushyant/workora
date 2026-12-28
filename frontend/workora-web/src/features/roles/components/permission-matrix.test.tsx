import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { PermissionMatrix } from './permission-matrix';

const catalog = [
  { module: 'employees', permissions: [
    { id: 'p-1', code: 'employees.view', name: 'View employees', module: 'employees', description: null },
    { id: 'p-2', code: 'employees.create', name: 'Create employees', module: 'employees', description: null },
  ] },
  { module: 'payroll', permissions: [{ id: 'p-3', code: 'payroll.view', name: 'View payroll', module: 'payroll', description: null }] },
];

describe('PermissionMatrix', () => {
  it('selects a whole module and toggles single permissions', () => {
    const onChange = vi.fn();
    render(<PermissionMatrix catalog={catalog} selected={new Set(['p-3'])} onChange={onChange} />);
    fireEvent.click(screen.getAllByText('Select all')[0]!);
    expect([...onChange.mock.calls[0]![0]].sort()).toEqual(['p-1', 'p-2', 'p-3']);
    fireEvent.click(screen.getByLabelText(/View payroll/));
    expect([...onChange.mock.calls[1]![0]]).toEqual([]);
  });

  it('filters by name or code', () => {
    render(<PermissionMatrix catalog={catalog} selected={new Set()} onChange={() => {}} />);
    fireEvent.change(screen.getByLabelText('Search permissions'), { target: { value: 'payroll' } });
    expect(screen.queryByText('View employees')).toBeNull();
    expect(screen.getByText('View payroll')).toBeInTheDocument();
  });

  it('is read-only for system roles', () => {
    render(<PermissionMatrix catalog={catalog} selected={new Set(['p-1'])} onChange={() => {}} readOnly />);
    expect(screen.queryByText('Select all')).toBeNull();
    expect(screen.getByLabelText(/View employees/)).toBeDisabled();
  });
});
