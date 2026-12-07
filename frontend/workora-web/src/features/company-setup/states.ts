/** Indian states and union territories by the two-letter code the API stores on a branch. */
export const INDIAN_STATES: ReadonlyArray<{ code: string; name: string }> = [
  { code: 'AN', name: 'Andaman and Nicobar Islands' }, { code: 'AP', name: 'Andhra Pradesh' }, { code: 'AR', name: 'Arunachal Pradesh' },
  { code: 'AS', name: 'Assam' }, { code: 'BR', name: 'Bihar' }, { code: 'CH', name: 'Chandigarh' }, { code: 'CG', name: 'Chhattisgarh' },
  { code: 'DH', name: 'Dadra and Nagar Haveli and Daman and Diu' }, { code: 'DL', name: 'Delhi' }, { code: 'GA', name: 'Goa' },
  { code: 'GJ', name: 'Gujarat' }, { code: 'HR', name: 'Haryana' }, { code: 'HP', name: 'Himachal Pradesh' }, { code: 'JK', name: 'Jammu and Kashmir' },
  { code: 'JH', name: 'Jharkhand' }, { code: 'KA', name: 'Karnataka' }, { code: 'KL', name: 'Kerala' }, { code: 'LA', name: 'Ladakh' },
  { code: 'LD', name: 'Lakshadweep' }, { code: 'MP', name: 'Madhya Pradesh' }, { code: 'MH', name: 'Maharashtra' }, { code: 'MN', name: 'Manipur' },
  { code: 'ML', name: 'Meghalaya' }, { code: 'MZ', name: 'Mizoram' }, { code: 'NL', name: 'Nagaland' }, { code: 'OD', name: 'Odisha' },
  { code: 'PY', name: 'Puducherry' }, { code: 'PB', name: 'Punjab' }, { code: 'RJ', name: 'Rajasthan' }, { code: 'SK', name: 'Sikkim' },
  { code: 'TN', name: 'Tamil Nadu' }, { code: 'TS', name: 'Telangana' }, { code: 'TR', name: 'Tripura' }, { code: 'UP', name: 'Uttar Pradesh' },
  { code: 'UK', name: 'Uttarakhand' }, { code: 'WB', name: 'West Bengal' },
];

/** The states whose professional tax slabs payroll deducts. */
export const PT_STATES: ReadonlySet<string> = new Set(['AP', 'GJ', 'KA', 'MH', 'TN', 'TS', 'WB']);

/** The state's name for a code, the code itself when unknown, or a dash when empty. */
export function stateLabel(code: string | null | undefined): string {
  if (!code) return '—';
  return INDIAN_STATES.find((s) => s.code === code)?.name ?? code;
}

/** True when payroll deducts professional tax for the state. */
export function hasProfessionalTax(code: string | null | undefined): boolean {
  return !!code && PT_STATES.has(code);
}
