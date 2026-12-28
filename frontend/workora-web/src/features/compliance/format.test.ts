import { describe, expect, it } from 'vitest';
import { bonusRate, decodeFile, financialYearLabel, financialYearOf, financialYearOptions, missingIdsSummary, previousMonth, proofProblem, proofTone, serviceLabel, taxFormName } from './format';

describe('financial year helpers', () => {
  it('labels and finds April-to-March years', () => {
    expect(financialYearLabel(2026)).toBe('2026-27');
    expect(financialYearLabel(2099)).toBe('2099-00');
    expect(financialYearOf('2027-03-31')).toBe(2026);
    expect(financialYearOf('2026-04-01')).toBe(2026);
  });

  it('names the tax form of a year', () => {
    expect(taxFormName(2025)).toBe('Form 16');
    expect(taxFormName(2026)).toBe('Form 130');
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

describe('gratuity and bonus helpers', () => {
  it('labels service in years and months', () => {
    expect(serviceLabel(5, 6)).toBe('5 yrs 6 mos');
    expect(serviceLabel(1, 0)).toBe('1 yr');
    expect(serviceLabel(0, 1)).toBe('1 mo');
    expect(serviceLabel(0, 0)).toBe('0 mos');
  });

  it('accepts a bonus rate from 8.33 to 20 only', () => {
    expect(bonusRate('8.33')).toBe(8.33);
    expect(bonusRate('20')).toBe(20);
    expect(bonusRate('8')).toBeNull();
    expect(bonusRate('21')).toBeNull();
    expect(bonusRate('')).toBeNull();
    expect(bonusRate('abc')).toBeNull();
  });
});

describe('tax proof files', () => {
  it('takes a PDF, JPG or PNG of up to 5 MB', () => {
    expect(proofProblem({ name: 'lic.PDF', size: 1000 })).toBeNull();
    expect(proofProblem({ name: 'rent.jpeg', size: 5 * 1024 * 1024 })).toBeNull();
    expect(proofProblem(null)).toBe('Choose the proof file');
    expect(proofProblem({ name: 'rent.webp', size: 10 })).toBe('Upload a PDF, JPG or PNG file');
    expect(proofProblem({ name: 'rent.pdf', size: 0 })).toBe('The file is empty');
    expect(proofProblem({ name: 'rent.pdf', size: 5 * 1024 * 1024 + 1 })).toBe('The file can be at most 5 MB');
  });

  it('colours a proof by its check', () => {
    expect([proofTone(1), proofTone(2), proofTone(3)]).toEqual(['warning', 'success', 'danger']);
  });
});
