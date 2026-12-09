import { describe, expect, it } from 'vitest';
import { looksLikeNumber, showNumber, statusTone } from './format';

describe('text message format', () => {
  it('shows Indian numbers in groups and leaves others as they are', () => {
    expect(showNumber('+919876543210')).toBe('+91 98765 43210');
    expect(showNumber('+447700900123')).toBe('+447700900123');
  });

  it('accepts what could be a mobile number', () => {
    expect(looksLikeNumber('98765 43210')).toBe(true);
    expect(looksLikeNumber('+44 (7700) 900-123')).toBe(true);
    expect(looksLikeNumber('12345')).toBe(false);
    expect(looksLikeNumber('98765x43210')).toBe(false);
    expect(looksLikeNumber('')).toBe(false);
  });

  it('colours statuses', () => {
    expect(statusTone(2)).toBe('success');
    expect(statusTone(3)).toBe('danger');
    expect(statusTone(1)).toBe('warning');
  });
});
