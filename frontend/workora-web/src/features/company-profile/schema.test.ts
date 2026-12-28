import { describe, expect, it } from 'vitest';
import { companyProfileSchema, toProfileRequest, type CompanyProfileForm } from './schema';

const base: CompanyProfileForm = {
  name: 'Acme India Pvt Ltd', email: '', phone: '', website: '', address: '', currency: 'INR', fiscalYearStartMonth: 4, stateCode: 'MH',
  registrationNumber: 'U72200MH2020PTC123456', taxId: 'ABCDE1234F', tan: 'MUMA12345B', gstin: '27ABCDE1234F1Z5',
  pfEstablishmentCode: 'MH/BAN/0012345/000', esicEmployerCode: '12345678901234567', ptRegistrationNumber: '27123456789P',
  taxSignatoryName: 'Meera Shah', taxSignatoryDesignation: 'Finance Head',
};
const errors = (v: Partial<CompanyProfileForm>) => {
  const r = companyProfileSchema.safeParse({ ...base, ...v });
  return r.success ? {} : Object.fromEntries(r.error.issues.map((i) => [i.path.join('.'), i.message]));
};

describe('company profile schema', () => {
  it('accepts a complete Indian profile, and an empty one', () => {
    expect(errors({})).toEqual({});
    expect(errors({ registrationNumber: '', taxId: '', tan: '', gstin: '', pfEstablishmentCode: '', esicEmployerCode: '', ptRegistrationNumber: '', stateCode: '' })).toEqual({});
  });

  it('wants the tax signatory with a designation, or neither', () => {
    expect(errors({ taxSignatoryName: '', taxSignatoryDesignation: '' })).toEqual({});
    expect(Object.keys(errors({ taxSignatoryName: '' }))).toEqual(['taxSignatoryName']);
    expect(Object.keys(errors({ taxSignatoryDesignation: ' ' }))).toEqual(['taxSignatoryDesignation']);
  });

  it('checks each registration format', () => {
    expect(Object.keys(errors({ registrationNumber: 'X123', taxId: 'ABC', tan: '123', gstin: 'NOPE', pfEstablishmentCode: '12', esicEmployerCode: '99', ptRegistrationNumber: '#' })).sort())
      .toEqual(['esicEmployerCode', 'gstin', 'pfEstablishmentCode', 'ptRegistrationNumber', 'registrationNumber', 'tan', 'taxId']);
  });

  it('needs the PAN inside the GSTIN and the GSTIN of the company state', () => {
    expect(errors({ gstin: '27ZZZZZ9999Z1Z5' }).gstin).toMatch(/PAN/);
    expect(errors({ stateCode: 'KA' }).gstin).toMatch(/Karnataka.*29/);
  });

  it('does not check CIN and PAN formats for a company outside India', () => {
    expect(errors({ currency: 'USD', registrationNumber: 'DE-12345', taxId: 'US-99' })).toEqual({});
  });

  it('sends ids in upper case without spaces, slashes in the PF code removed, and empty fields as null', () => {
    const body = toProfileRequest({ ...base, taxId: ' abcde 1234f ', website: ' ', stateCode: '' });
    expect(body).toMatchObject({ taxId: 'ABCDE1234F', pfEstablishmentCode: 'MHBAN0012345000', website: null, stateCode: null });
  });
});
