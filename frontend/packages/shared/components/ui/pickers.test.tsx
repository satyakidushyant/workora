import { fireEvent, render, screen, within } from '@testing-library/react';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { Input, Select } from './input';
import { isoDate, monthGrid, parseIso } from './pickers';

describe('date helpers', () => {
  it('reads and writes local dates', () => {
    expect(isoDate(new Date(2026, 0, 5))).toBe('2026-01-05');
    expect(parseIso('2026-02-30')).toBeNull();
    expect(parseIso('x')).toBeNull();
    expect(isoDate(parseIso('2024-02-29')!)).toBe('2024-02-29');
  });
  it('starts the month grid on Monday', () => {
    const g = monthGrid(2026, 11); // December 2026 starts on a Tuesday
    expect(g).toHaveLength(42);
    expect(isoDate(g[0]!)).toBe('2026-11-30');
    expect(isoDate(g[1]!)).toBe('2026-12-01');
  });
});

function Pick({ onChange }: { onChange: (v: string) => void }) {
  const [v, setV] = useState('b');
  return (
    <Select aria-label="Fruit" value={v} onChange={(e) => { setV(e.target.value); onChange(e.target.value); }}>
      <option value="a">Apple</option><option value="b">Banana</option><option value="c" disabled>Cherry</option><option value="d">Date</option>
    </Select>
  );
}

describe('glass select', () => {
  it('opens its own list and picks with the keyboard, skipping disabled options', () => {
    const changed = vi.fn();
    render(<Pick onChange={changed} />);
    const select = screen.getByRole('combobox', { name: 'Fruit' });
    fireEvent.keyDown(select, { key: 'Enter' });
    const list = screen.getByRole('listbox');
    expect(within(list).getByRole('option', { name: 'Banana' })).toHaveAttribute('aria-selected', 'true');
    fireEvent.keyDown(list, { key: 'ArrowDown' });
    fireEvent.keyDown(list, { key: 'Enter' });
    expect(changed).toHaveBeenCalledWith('d');
    expect(select).toHaveValue('d');
  });
  it('picks with the mouse', () => {
    const changed = vi.fn();
    render(<Pick onChange={changed} />);
    fireEvent.mouseDown(screen.getByRole('combobox', { name: 'Fruit' }), { button: 0 });
    fireEvent.click(within(screen.getByRole('listbox')).getByRole('option', { name: 'Apple' }));
    expect(changed).toHaveBeenCalledWith('a');
  });
  it('still takes a plain change event', () => {
    const changed = vi.fn();
    render(<Pick onChange={changed} />);
    fireEvent.change(screen.getByRole('combobox', { name: 'Fruit' }), { target: { value: 'a' } });
    expect(changed).toHaveBeenCalledWith('a');
  });
});

describe('glass date', () => {
  it('writes the picked day into the input', () => {
    const changed = vi.fn();
    render(<Input type="date" aria-label="From" defaultValue="2026-12-11" min="2026-12-05" onChange={(e) => changed(e.target.value)} />);
    fireEvent.keyDown(screen.getByLabelText('From'), { key: 'ArrowDown', altKey: true });
    expect(screen.getByRole('button', { name: 'Choose month and year' })).toHaveTextContent('December 2026');
    expect(document.querySelector('[data-date="2026-12-04"]')).toBeDisabled();
    fireEvent.click(document.querySelector('[data-date="2026-12-24"]')!);
    expect(changed).toHaveBeenCalledWith('2026-12-24');
    expect(screen.getByLabelText('From')).toHaveValue('2026-12-24');
  });
});
