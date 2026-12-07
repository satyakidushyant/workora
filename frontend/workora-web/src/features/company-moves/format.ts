import { formatDate } from '@workora/shared/lib/utils';
import { CompanyMoveMessages as Msg } from './messages';
import type { EmployeeRecord } from './types';

/** "15 Jan 2024 – 30 Jun 2026" for a record that ended, "since 1 Jul 2026" for the current one. */
export function recordPeriod(r: Pick<EmployeeRecord, 'hireDate' | 'leftOn'>): string {
  return r.leftOn ? `${formatDate(r.hireDate)} – ${formatDate(r.leftOn)}` : Msg.Since(formatDate(r.hireDate));
}

/** The default move date: today, but not before the earliest date allowed. */
export function defaultMoveDate(today: string, earliest: string): string {
  return earliest > today ? earliest : today;
}
