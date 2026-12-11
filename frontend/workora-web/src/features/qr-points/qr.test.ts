import { describe, expect, it } from 'vitest';
import { displayLink, keyFromHash, scanUrl, secondsLeft } from './qr';

describe('qr links', () => {
  it('puts the display key in the fragment', () => expect(displayLink('https://app.test', 'wkq_ab12_xY-z')).toBe('https://app.test/qr-display#k=wkq_ab12_xY-z'));
  it('builds the scan page link', () => expect(scanUrl('https://app.test', 'a.b.c')).toBe('https://app.test/app/qr?c=a.b.c'));
  it('reads a key from the fragment', () => expect(keyFromHash('#k=wkq_ab12_xY-z')).toBe('wkq_ab12_xY-z'));
  it('refuses anything else', () => { expect(keyFromHash('#k=wkd_ab_x')).toBeNull(); expect(keyFromHash('')).toBeNull(); expect(keyFromHash('#k=wkq_ab<script>')).toBeNull(); });
  it('counts seconds left', () => { expect(secondsLeft('2026-12-11T10:00:30Z', Date.parse('2026-12-11T10:00:00.2Z'))).toBe(30); expect(secondsLeft('2026-12-11T10:00:00Z', Date.parse('2026-12-11T10:00:05Z'))).toBe(0); });
});
