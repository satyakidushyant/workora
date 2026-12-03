'use client';

import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { Button } from '@/components/ui/button';
import { clearDataCache } from '@/lib/navigation';
import { daysUntil, formatDate } from '@/lib/utils';
import { bootstrapSession } from '@/services/session';
import { useSessionStore } from '@/store/session.store';
import { useSupportModeStore } from '@/store/support-mode.store';

/** Always visible while a platform user acts inside an organization (Comprehensive Docs §6.3). */
export function SupportModeBanner() {
  const router = useRouter();
  const { active, target, exit } = useSupportModeStore();
  const writeAllowed = useSessionStore((s) => s.me?.supportWriteAllowed);
  if (!active || !target) return null;

  const onExit = async () => {
    const tenantUuid = target.tenantUuid;
    exit();
    clearDataCache();
    // The platform token is unchanged; only /auth/me must be read again without the support headers.
    useSessionStore.setState({ me: null, status: 'idle' });
    await bootstrapSession().catch(() => undefined);
    router.push(`/platform/organizations/${tenantUuid}`);
  };

  return (
    <div className="flex flex-wrap items-center justify-between gap-2 bg-amber-500 px-4 py-2 text-sm text-amber-950">
      <p>
        <strong>Support mode:</strong> viewing <strong>{target.tenantName}</strong>
        {writeAllowed ? ' with write access' : ' (read-only)'}. Reason: {target.reason}
      </p>
      <Button size="sm" variant="secondary" onClick={onExit}>Exit support mode</Button>
    </div>
  );
}

/** Trial, grace period and read-only notices for the organization. */
export function SubscriptionBanner() {
  const me = useSessionStore((s) => s.me);
  const readOnlyNotice = useSessionStore((s) => s.readOnlyNotice);
  const sub = me?.subscription;
  if (!sub || me?.userType === 'platform') return null;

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
    <div className={danger ? 'bg-red-600 px-4 py-2 text-sm text-white' : 'bg-brand-600 px-4 py-2 text-sm text-white'}>
      {text}{' '}
      {isAdmin && <Link href="/app/organization" className="font-medium underline">See subscription</Link>}
    </div>
  );
}
