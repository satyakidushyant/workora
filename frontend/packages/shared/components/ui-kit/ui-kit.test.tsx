import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { UiKit } from './ui-kit';

describe('UiKit', () => {
  it('renders every section', () => {
    render(<UiKit />);
    for (const name of ['Basics', 'Forms', 'Navigation', 'Content', 'Feedback', 'Data and charts', 'Advanced']) {
      expect(screen.getByRole('heading', { level: 2, name })).toBeInTheDocument();
    }
  });

  it('moves a kanban card with its move menu', () => {
    render(<UiKit />);
    fireEvent.change(screen.getByLabelText('Move Dev Patel to'), { target: { value: 'hired' } });
    expect(screen.getByRole('region', { name: 'Hired' })).toHaveTextContent('Dev Patel');
  });

  it('opens the command menu with Ctrl K and filters it', () => {
    render(<UiKit />);
    fireEvent.keyDown(window, { key: 'k', ctrlKey: true });
    fireEvent.change(screen.getByRole('textbox', { name: 'Search pages and actions' }), { target: { value: 'excel' } });
    expect(screen.getAllByRole('option').map((o) => o.textContent)).toEqual(['Export attendance']);
  });

  it('fills every OTP box from a paste', () => {
    render(<UiKit />);
    fireEvent.paste(screen.getByLabelText('Digit 1'), { clipboardData: { getData: () => '123456' } });
    expect(screen.getByLabelText('Digit 6')).toHaveValue('6');
  });
});
