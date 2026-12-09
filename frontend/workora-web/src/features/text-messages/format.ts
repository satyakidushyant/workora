import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { SmsStatuses, type SmsStatusCode } from './types';

/** Badge colour of a text's status. */
export const statusTone = (s: SmsStatusCode): BadgeTone =>
  s === SmsStatuses.Sent ? 'success' : s === SmsStatuses.Failed ? 'danger' : 'warning';

/** An Indian number in international form as +91 98765 43210; others as given. */
export function showNumber(n: string): string {
  const m = /^\+91(\d{5})(\d{5})$/.exec(n);
  return m ? `+91 ${m[1]} ${m[2]}` : n;
}

/** Whether a typed number could be a mobile number (the server decides). */
export function looksLikeNumber(raw: string): boolean {
  const t = raw.trim();
  if (!/^\+?[0-9 ().-]+$/.test(t)) return false;
  const digits = t.replace(/\D/g, '').length;
  return digits >= 8 && digits <= 15;
}
