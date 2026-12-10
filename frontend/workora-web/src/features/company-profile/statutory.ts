/** Indian statutory registrations of a company: formats and cross-checks, the same rules the API applies. */

/** GST state code (first two digits of a GSTIN) by the two-letter state code. */
export const GST_STATE_CODES: Readonly<Record<string, string>> = {
  JK: '01', HP: '02', PB: '03', CH: '04', UK: '05', HR: '06', DL: '07', RJ: '08', UP: '09', BR: '10', SK: '11', AR: '12',
  NL: '13', MN: '14', MZ: '15', TR: '16', ML: '17', AS: '18', WB: '19', JH: '20', OD: '21', CG: '22', MP: '23', GJ: '24',
  DH: '26', KA: '29', GA: '30', LD: '31', KL: '32', TN: '33', PY: '34', AN: '35', TS: '36', AP: '37', LA: '38',
};

/** Upper case without spaces. */
export const normalizeId = (v: string | null | undefined) => (v ?? '').replace(/\s+/g, '').toUpperCase();
/** Upper case without spaces, slashes or dashes (EPFO codes are often written MH/BAN/12345). */
export const normalizeCode = (v: string | null | undefined) => normalizeId(v).replace(/[/-]/g, '');

export const isCin = (v: string) => /^[LU][0-9]{5}[A-Z]{2}[0-9]{4}[A-Z]{3}[0-9]{6}$/.test(v);
export const isPan = (v: string) => /^[A-Z]{5}[0-9]{4}[A-Z]$/.test(v);
export const isTan = (v: string) => /^[A-Z]{4}[0-9]{5}[A-Z]$/.test(v);
export const isGstin = (v: string) => /^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$/.test(v);
export const isPfCode = (v: string) => /^[A-Z]{5}[0-9]{1,10}$/.test(v);
export const isEsicCode = (v: string) => /^[0-9]{17}$/.test(v);
export const isPtNumber = (v: string) => /^[A-Z0-9]{1,30}$/.test(v);

/** True unless both are well formed and the GSTIN does not carry the PAN in characters 3 to 12. */
export const gstinMatchesPan = (gstin: string, pan: string) => !isGstin(gstin) || !isPan(pan) || gstin.slice(2, 12) === pan;

/** True unless both are set and the GSTIN does not start with the state's GST code. */
export const gstinMatchesState = (gstin: string, state: string) => {
  const code = GST_STATE_CODES[state];
  return !isGstin(gstin) || !code || gstin.startsWith(code);
};
