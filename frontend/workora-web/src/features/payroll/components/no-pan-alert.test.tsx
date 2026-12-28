import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { NoPanAlert } from './no-pan-alert';

const asha = { employeeId: 'a-1', employeeCode: 'E001', employeeName: 'Asha Rao', tax: 18750, panAdded: false };

describe('NoPanAlert', () => {
  it('shows nothing when nobody is taxed for want of a PAN', () => {
    const { container } = render(<NoPanAlert people={[]} canOpen />);
    expect(container.innerHTML).toBe('');
  });

  it('names each person with the tax and links to their page', () => {
    render(<NoPanAlert people={[asha, { ...asha, employeeId: 'a-2', employeeName: 'Raj Shah', panAdded: true }]} canOpen />);
    expect(screen.getByText('2 employees are taxed at 20% because no PAN is on file')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Asha Rao' }).getAttribute('href')).toBe('/app/employees/a-1');
    expect(screen.getAllByText('18,750.00')).toHaveLength(2);
    expect(screen.getAllByText(/calculate again$/)).toHaveLength(1);
  });

  it('has no links for someone who cannot open employees', () => {
    render(<NoPanAlert people={[asha]} canOpen={false} />);
    expect(screen.queryByRole('link')).toBeNull();
  });
});
