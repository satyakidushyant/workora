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

describe('glass time', () => {
  it('reads times', async () => {
    const { parseTime, timeValue } = await import('./pickers');
    expect(parseTime('18:05')).toEqual({ h: 18, m: 5, rest: '' });
    expect(parseTime('24:00')).toBeNull();
    expect(timeValue(7, 3)).toBe('07:03');
  });
  it('writes picked hour, minute and AM/PM into the input', () => {
    const changed = vi.fn();
    render(<Input type="time" aria-label="Start" defaultValue="09:30" onChange={(e) => changed(e.target.value)} />);
    fireEvent.keyDown(screen.getByLabelText('Start'), { key: 'ArrowDown', altKey: true });
    const minute = screen.getByRole('listbox', { name: 'Minute' });
    fireEvent.click(within(minute).getByRole('option', { name: '45' }));
    expect(changed).toHaveBeenLastCalledWith('09:45');
    const half = screen.queryByRole('listbox', { name: 'AM or PM' });
    if (half) {
      fireEvent.click(within(half).getByRole('option', { name: 'PM' }));
      expect(changed).toHaveBeenLastCalledWith('21:45');
    } else {
      fireEvent.click(within(screen.getByRole('listbox', { name: 'Hour' })).getByRole('option', { name: '21' }));
      expect(changed).toHaveBeenLastCalledWith('21:45');
    }
  });
});

describe('panel wheel', () => {
  it('scrolls a picker list with the wheel even when the page blocks it', () => {
    render(<Input type="time" aria-label="Start" defaultValue="09:30" />);
    fireEvent.keyDown(screen.getByLabelText('Start'), { key: 'ArrowDown', altKey: true });
    const minutes = screen.getByRole('listbox', { name: 'Minute' });
    Object.defineProperty(minutes, 'scrollHeight', { value: 2000, configurable: true });
    Object.defineProperty(minutes, 'clientHeight', { value: 224, configurable: true });
    minutes.style.overflowY = 'auto'; // jsdom has no stylesheet
    minutes.scrollTop = 100;
    const wheel = new WheelEvent('wheel', { deltaY: 120, bubbles: true, cancelable: true });
    within(minutes).getByRole('option', { name: '10' }).dispatchEvent(wheel);
    expect(wheel.defaultPrevented).toBe(true);
    expect(minutes.scrollTop).toBe(220);
  });
});

describe('glass month and date-time', () => {
  it('picks a month into a month field', () => {
    const changed = vi.fn();
    render(<Input type="month" aria-label="Month" defaultValue="2026-12" onChange={(e) => changed(e.target.value)} />);
    fireEvent.keyDown(screen.getByLabelText('Month'), { key: 'ArrowDown', altKey: true });
    expect(screen.getByRole('gridcell', { name: 'December 2026' })).toHaveAttribute('aria-selected', 'true');
    fireEvent.click(screen.getByRole('button', { name: 'Previous year' }));
    fireEvent.click(screen.getByRole('gridcell', { name: 'March 2025' }));
    expect(changed).toHaveBeenLastCalledWith('2025-03');
  });
  it('writes date and time into a date-time field', () => {
    const changed = vi.fn();
    render(<Input type="datetime-local" aria-label="When" defaultValue="2026-12-11T09:30" onChange={(e) => changed(e.target.value)} />);
    fireEvent.keyDown(screen.getByLabelText('When'), { key: 'ArrowDown', altKey: true });
    fireEvent.click(document.querySelector('[data-date="2026-12-15"]')!);
    expect(changed).toHaveBeenLastCalledWith('2026-12-15T09:30');
    fireEvent.click(within(screen.getByRole('listbox', { name: 'Minute' })).getByRole('option', { name: '45' }));
    expect(changed).toHaveBeenLastCalledWith('2026-12-15T09:45');
  });
});
