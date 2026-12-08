import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { EmailStatuses, type EmailStatusCode } from './types';

/** Badge colour of an email's status. */
export const statusTone = (s: EmailStatusCode): BadgeTone =>
  s === EmailStatuses.Sent ? 'success' : s === EmailStatuses.Failed ? 'danger' : 'warning';

/** The placeholders in wording, without braces, in order of first use. */
export function placeholdersIn(text: string): string[] {
  const found: string[] = [];
  for (const [, name = ''] of text.matchAll(/\{\{\s*(\w+)\s*\}\}/g)) if (!found.includes(name)) found.push(name);
  return found;
}

/** Placeholders used in the subject or text that this email does not know. */
export const unknownPlaceholders = (subject: string, body: string, known: string[]) =>
  placeholdersIn(`${subject}\n${body}`).filter((p) => !known.includes(p));

/** Puts `{{name}}` into text at the cursor (or the end), returning the new text and where the cursor goes. */
export function insertAt(text: string, start: number | null, end: number | null, name: string) {
  const token = `{{${name}}}`;
  const from = start ?? text.length;
  const to = end ?? from;
  return { text: text.slice(0, from) + token + text.slice(to), cursor: from + token.length };
}

/** Empty strings as null, trimmed. */
export const orNull = (v: string) => (v.trim() === '' ? null : v.trim());
