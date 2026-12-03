import { describe, expect, it } from 'vitest';
import { decodeFile, financialYearLabel, financialYearOf, financialYearOptions, missingIdsSummary, previousMonth } from './format';

describe('financial year helpers', () => {
  it('labels and finds April-to-March years', () => {
    expect(financialYearLabel(2026)).toBe('2026-27');
    expect(financialYearLabel(2099)).toBe('2099-00');
    expect(financialYearOf('2027-03-31')).toBe(2026);
    expect(financialYearOf('2026-04-01')).toBe(2026);
  });

  it('steps back a month across years', () => {
    expect(previousMonth('2026-01')).toBe('2025-12');
    expect(previousMonth('2026-11')).toBe('2026-10');
  });

  it('offers next year first', () => {
    expect(financialYearOptions(2026, 2)).toEqual([2027, 2026, 2025, 2024]);
  });
});

describe('statutory files', () => {
  it('decodes utf-8 base64 content', () => {
    const text = 'UAN#~#ASHA RAO\n';
    const b64 = btoa(String.fromCharCode(...new TextEncoder().encode(text)));
    expect(decodeFile({ fileName: 'x.txt', contentType: 'text/plain', fileContentBase64: b64 })).toBe(text);
  });

  it('summarises missing numbers', () => {
    expect(missingIdsSummary({ missingUan: 0, missingEsicNumber: 0, missingPan: 0 })).toBeNull();
    expect(missingIdsSummary({ missingUan: 2, missingEsicNumber: 0, missingPan: 1 })).toBe('2 without a UAN (PF), 1 without a PAN (TDS)');
  });
});
