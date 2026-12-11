'use client';

import Link from 'next/link';
import { daysUntil, formatDate } from '@workora/shared/lib/utils';
import { useSessionStore } from '@workora/shared/store/session.store';

/** Trial, grace period and read-only notices for the organization. */
export function SubscriptionBanner() {
  const me = useSessionStore((s) => s.me);
  const readOnlyNotice = useSessionStore((s) => s.readOnlyNotice);
  const sub = me?.subscription;
  if (!sub) return null;

  const isAdmin = me.roles.includes('TenantAdmin');
  let text: string | null = null;
  let danger = false;

  if (sub.isReadOnly || readOnlyNotice) {
    text = 'Your subscription has ended. The organization is read-only until it is renewed.';
    danger = true;
  } else if (sub.status === 'PastDue') {
    text = `Payment is overdue. Access becomes read-only on ${formatDate(sub.graceUntil)}.`;
    danger = true;
  } else if (sub.status === 'Trial') {
    const days = daysUntil(sub.endDate);
    if (days !== null && days <= 7) text = `Your trial of ${sub.planName} ends in ${Math.max(days, 0)} day${days === 1 ? '' : 's'}.`;
  }
  if (!text) return null;

  return (
    <div className={danger ? 'bg-red-600 px-4 py-2 text-sm text-white' : 'bg-brand-300 px-4 py-2 text-sm text-slate-900'}>
      {text}{' '}
      {isAdmin && <Link href="/app/organization" className="font-medium underline">See subscription</Link>}
    </div>
  );
}
