import { describe, expect, it } from 'vitest';
import { cellText, keepSort, monthOf, opsFor, outputColumns, rowsText, startDefinition, toggleColumn, toSend } from './builder';
import type { BuilderDataset } from './types';

const leave: BuilderDataset = {
  key: 'leave', label: 'Leave requests', description: '', hasDates: true,
  columns: [
    { key: 'code', label: 'Employee code', type: 'text', isDefault: true },
    { key: 'department', label: 'Department', type: 'text' },
    { key: 'from', label: 'From', type: 'date', isDefault: true },
    { key: 'days', label: 'Days', type: 'number', isDefault: true },
  ],
};
const employees: BuilderDataset = { ...leave, key: 'employees', hasDates: false };

describe('report builder', () => {
  it('starts with the usual columns and this month', () => {
    expect(monthOf('2026-02-10')).toEqual({ from: '2026-02-01', to: '2026-02-28' });
    expect(startDefinition(leave, '2026-12-07')).toEqual({
      dataset: 'leave', columns: ['code', 'from', 'days'], filters: [], from: '2026-12-01', to: '2026-12-31', groupBy: null, sortBy: null, sortDescending: false,
    });
    expect(startDefinition(employees, '2026-12-07').from).toBeNull();
  });

  it('offers the operators of each type', () => {
    expect(opsFor('text').map((o) => o.value)).toEqual(['is', 'isNot', 'contains']);
    expect(opsFor('date').map((o) => o.label)).toEqual(['on', 'not on', 'after', 'before']);
    expect(opsFor('number').map((o) => o.value)).toEqual(['is', 'isNot', 'gt', 'lt']);
  });

  it('lays out grouped columns like the server', () => {
    const d = { ...startDefinition(leave, '2026-12-07'), groupBy: 'department' };
    expect(outputColumns(d, leave).map((c) => c.label)).toEqual(['Department', 'Rows', 'Total days']);
    expect(outputColumns({ ...d, groupBy: null }, leave).map((c) => c.key)).toEqual(['code', 'from', 'days']);
  });

  it('keeps the data set order and drops a sort that is gone', () => {
    const d = { ...startDefinition(leave, '2026-12-07'), sortBy: 'days' };
    expect(toggleColumn(d, leave, 'department', true).columns).toEqual(['code', 'department', 'from', 'days']);
    expect(toggleColumn(d, leave, 'days', false)).toMatchObject({ columns: ['code', 'from'], sortBy: null });
    expect(keepSort({ ...d, groupBy: 'department', sortBy: 'rows' }, leave).sortBy).toBe('rows');
    expect(toSend({ ...d, filters: [{ column: '', op: 'is', value: '' }, { column: 'code', op: 'is', value: 'E1' }] }, employees))
      .toMatchObject({ filters: [{ column: 'code' }], from: null, to: null });
  });

  it('shows cells and row counts', () => {
    expect(cellText(123456.5, 'number')).toBe('1,23,456.5');
    expect(cellText('2026-11-03', 'date')).toBe('03 Nov 2026');
    expect(cellText(null, 'text')).toBe('—');
    expect(rowsText(200, 1234)).toBe('Showing 200 of 1,234 rows. The Excel file has them all.');
    expect(rowsText(1, 1)).toBe('1 row.');
    expect(rowsText(0, 0)).toBe('No rows match.');
  });
});
