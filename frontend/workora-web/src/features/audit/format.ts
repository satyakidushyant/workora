import { format, parseISO } from 'date-fns';
import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { isUuid } from '@workora/shared/lib/ids';
import { AuditMessages } from './messages';
import type { AuditChange, AuditEntry } from './types';

const actionLabels: Record<string, string> = {
  Created: 'Added',
  Updated: 'Changed',
  Deleted: 'Deleted',
  Restored: 'Restored',
  SupportAccess: 'Support viewed',
  SupportWrite: 'Support changed',
};

const actionTones: Record<string, BadgeTone> = { Created: 'success', Updated: 'info', Deleted: 'danger', Restored: 'warning' };

/** An action in words, e.g. Updated → Changed. */
export const actionLabel = (action: string) => actionLabels[action] ?? words(action);

export const actionTone = (action: string): BadgeTone => actionTones[action] ?? 'neutral';

/** A code name in words: LeaveRequest → Leave request, PANNumber → PAN number. */
export function words(name: string): string {
  const spaced = name
    .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
    .replace(/([A-Z]+)([A-Z][a-z])/g, '$1 $2')
    .trim();
  if (!spaced) return name;
  return spaced
    .split(' ')
    .map((w, i) => (i === 0 || /^[A-Z0-9]+$/.test(w) ? w : w.toLowerCase()))
    .join(' ');
}

/** The changed fields in a line: the first three and how many more. */
export function changeSummary(entry: AuditEntry, more: (n: number) => string): string {
  const fields = entry.changes.map((c) => words(c.field));
  if (fields.length <= 3) return fields.join(', ');
  return `${fields.slice(0, 3).join(', ')} ${more(fields.length - 3)}`;
}

/** A browser name from its user agent, or the start of it. */
export function browserOf(ua: string | null | undefined): string {
  if (!ua || ua === 'unknown') return '—';
  if (/Edg\//.test(ua)) return 'Edge';
  if (/OPR\//.test(ua)) return 'Opera';
  if (/Chrome\//.test(ua)) return 'Chrome';
  if (/Firefox\//.test(ua)) return 'Firefox';
  if (/Safari\//.test(ua)) return 'Safari';
  return ua.length > 30 ? `${ua.slice(0, 30)}…` : ua;
}

/** A time in the reader's time zone, e.g. 4 Dec 2026, 16:39. */
export const when = (iso: string) => format(parseISO(iso), 'd MMM yyyy, HH:mm');

/** The audit log opened on one record's history. */
export const historyHref = (entityName: string, entityId: string) =>
  `/app/audit?entity=${encodeURIComponent(entityName)}&id=${encodeURIComponent(entityId)}`;

/** The audit log tab named in its address (alerts link to sign-ins), else changes; a record in the address opens changes. */
export function tabFromQuery(tab: string | null): 'changes' | 'signins' | 'archive' {
  return tab === 'signins' || tab === 'archive' ? tab : 'changes';
}

/** "1 Dec 2024" for a yyyy-MM-dd day. */
export const day = (iso: string) => format(parseISO(iso), 'd MMM yyyy');

/** Keep periods to choose from: whole years in the range, the 18-month step, and the current value if it is neither. */
export function keepChoices(min: number, max: number, current: number): number[] {
  const choices = new Set<number>([current]);
  for (let n = min; n <= max; n++) if (n % 12 === 0 || n === 18) choices.add(n);
  return [...choices].filter((n) => n >= min && n <= max).sort((a, b) => a - b);
}

/** The first 12 characters of a SHA-256, enough to compare by eye; the full value is in the title. */
export const shortHash = (sha256: string) => sha256.slice(0, 12);

/** A field value for display: empty shows as a dash. */
export const shown = (value: string | null) => (value == null || value === '' ? '—' : value);

/** A record's number, or null when it has none to show: records known by uuid never show it (FR-AC.17). */
export const recordNumber = (entityId: string | null) => (!entityId || isUuid(entityId) ? null : entityId);

/** A field before and after for display. A uuid points at another record and is not shown; two different ones read differently. */
export function shownChange({ old, new: now }: Pick<AuditChange, 'old' | 'new'>): { old: string; new: string } {
  return {
    old: isUuid(old) ? AuditMessages.LinkedRecord : shown(old),
    new: isUuid(now) ? (isUuid(old) && old !== now ? AuditMessages.OtherLinkedRecord : AuditMessages.LinkedRecord) : shown(now),
  };
}

/** Drops empty filters so they are not sent. */
export function cleanQuery<T extends object>(q: T): Partial<T> {
  return Object.fromEntries(Object.entries(q).filter(([, v]) => v !== undefined && v !== null && v !== '' && v !== false)) as Partial<T>;
}
