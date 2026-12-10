'use client';

import { ArrowLeft, ExternalLink, Eye } from 'lucide-react';
import Link from 'next/link';
import { use, useState } from 'react';
import { Badge, statusTone } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Can } from '@workora/shared/components/access/access';
import { AllModuleCodes, moduleLabel } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { ClosedOrganizationCard } from '@/features/platform/components/closed-organization';
import { EditProfileModal, StatusActionModal, SubscriptionModal, SupportEntryModal } from '@/features/platform/components/organization-actions';
import { OpenAsOrganizationModal } from '@/features/support/components/open-as-organization';
import { OpenAsOrganizationMessages } from '@/features/support/messages';
import { useOrganization, usePlans } from '@/features/platform/hooks/usePlatform';
import { platformService } from '@/features/platform/services/platform.service';
import type { TenantProfile } from '@/features/platform/types';
import { formatDate, formatNumber } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { OrganizationProfileMessages, PlatformMessages } from '@/features/platform/messages';

/** "India (IN)" for a country code, or the code when the browser has no name for it. */
const countryLabel = (code: string) => {
  try {
    const name = new Intl.DisplayNames(['en'], { type: 'region' }).of(code);
    return name && name !== code ? `${name} (${code})` : code;
  } catch {
    return code;
  }
};

export default function OrganizationDetailPage({ params }: { params: Promise<{ uuid: string }> }) {
  const { uuid } = use(params);
  const { data: org, error, isLoading, mutate } = useOrganization(uuid);
  const { data: plans } = usePlans();
  const [supportOpen, setSupportOpen] = useState(false);
  const [portalOpen, setPortalOpen] = useState(false);
  const [subOpen, setSubOpen] = useState(false);
  const [profileOpen, setProfileOpen] = useState(false);
  const [statusAction, setStatusAction] = useState<'suspend' | 'reactivate' | 'cancel' | null>(null);
  const [savingModule, setSavingModule] = useState<string | null>(null);

  const updated = (profile: TenantProfile) => {
    void mutate(profile, { revalidate: false });
    setSubOpen(false);
    setStatusAction(null);
  };

  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !org) return <div className="space-y-4"><Skeleton className="h-10 w-72" /><Skeleton className="h-48" /><Skeleton className="h-64" /></div>;

  const sub = org.subscription;
  const planModules = new Set(plans?.find((p) => p.uuid === sub.planUuid)?.modules ?? []);
  const overrides = new Map(sub.overrides.map((o) => [o.moduleCode, o.isEnabled]));

  const toggleModule = async (code: string) => {
    const effective = sub.modules.includes(code);
    const next = new Map(overrides);
    // Back to the plan default when the new state equals it, otherwise an explicit override.
    if (planModules.has(code) === !effective) next.delete(code);
    else next.set(code, !effective);
    setSavingModule(code);
    try {
      const profile = await platformService.setModules(org.uuid, [...next].map(([moduleCode, isEnabled]) => ({ moduleCode, isEnabled })));
      void mutate(profile, { revalidate: false });
      toast.success(effective ? PlatformMessages.ModuleDisabled(code) : PlatformMessages.ModuleEnabled(code));
    } catch {
      // The interceptor shows the error.
    } finally {
      setSavingModule(null);
    }
  };

  const closed = org.status === 'Cancelled';

  return (
    <>
      <Link href="/organizations" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Organizations</Link>
      <PageHeader
        title={org.name}
        description={<span className="flex items-center gap-2">{org.code} <Badge tone={statusTone(org.status)}>{org.status}</Badge></span>}
        actions={
          <>
            <Can permission={Permissions.TenantSupport}>
              <Button variant="secondary" onClick={() => setPortalOpen(true)} disabled={closed}><ExternalLink className="h-4 w-4" aria-hidden /> {OpenAsOrganizationMessages.Button}</Button>
              <Button variant="secondary" onClick={() => setSupportOpen(true)} disabled={closed}><Eye className="h-4 w-4" /> Support view</Button>
            </Can>
            {org.status === 'Suspended' ? (
              <Button onClick={() => setStatusAction('reactivate')}>Reactivate</Button>
            ) : !closed ? (
              <Button variant="secondary" onClick={() => setStatusAction('suspend')}>Suspend</Button>
            ) : null}
            {!closed && <Button variant="danger" onClick={() => setStatusAction('cancel')}>Cancel</Button>}
          </>
        }
      />

      {org.suspendedReason && org.status === 'Suspended' && <div className="mb-6"><Alert tone="danger" title="Suspended">{org.suspendedReason}</Alert></div>}

      {closed && <ClosedOrganizationCard org={org} onPurged={() => mutate()} />}

      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader title="Profile" actions={!closed && <Button size="sm" variant="secondary" onClick={() => setProfileOpen(true)}>{OrganizationProfileMessages.Edit}</Button>} />
          <CardBody>
            <DefinitionList items={[
              { label: 'Legal name', value: org.legalName },
              { label: 'Email', value: org.primaryEmail },
              { label: 'Phone', value: org.phone },
              { label: 'Country', value: countryLabel(org.countryCode) },
              { label: 'Time zone', value: org.timeZone },
            ]} />
          </CardBody>
        </Card>
        <Card>
          <CardHeader title="Subscription" actions={!closed && plans && <Button size="sm" variant="secondary" onClick={() => setSubOpen(true)}>Change</Button>} />
          <CardBody>
            <DefinitionList items={[
              { label: 'Plan', value: sub.planName },
              { label: 'Status', value: <Badge tone={statusTone(sub.status)}>{sub.status ?? '—'}</Badge> },
              { label: 'Period', value: `${formatDate(sub.startDate)} – ${formatDate(sub.endDate)}` },
              { label: 'Grace until', value: formatDate(sub.graceUntil) },
              { label: 'Employees', value: `${formatNumber(sub.seatsUsed)} of ${sub.seatLimit ? formatNumber(sub.seatLimit) : 'unlimited'}` },
              { label: 'Companies', value: `${formatNumber(sub.companiesUsed)} of ${sub.companyLimit ? formatNumber(sub.companyLimit) : 'unlimited'}` },
            ]} />
            {sub.isReadOnly && <div className="mt-4"><Alert tone="warning" title="Read-only: the subscription has ended." /></div>}
          </CardBody>
        </Card>
      </div>

      <Card className="mt-6">
        <CardHeader title="Modules" description="Plan modules plus overrides for this organization. Click a module to switch it on or off." />
        <CardBody className="flex flex-wrap gap-2">
          {AllModuleCodes.map((code) => {
            const on = sub.modules.includes(code);
            const overridden = overrides.has(code);
            return (
              <button
                key={code}
                disabled={closed || savingModule !== null}
                onClick={() => toggleModule(code)}
                aria-pressed={on}
                title={overridden ? 'Override of the plan default' : planModules.has(code) ? 'Included in the plan' : 'Not in the plan'}
                className={`rounded-md border px-2.5 py-1 text-xs font-medium transition-colors disabled:opacity-60 ${
                  on ? 'border-brand-200 bg-brand-50 text-brand-700 dark:border-brand-800 dark:bg-brand-950 dark:text-brand-300' : 'border-slate-200 text-slate-400 dark:border-slate-700'
                } ${overridden ? 'ring-1 ring-amber-400' : ''}`}
              >
                {moduleLabel(code)}
              </button>
            );
          })}
        </CardBody>
      </Card>

      <EditProfileModal org={org} open={profileOpen} onOpenChange={setProfileOpen} onDone={updated} />
      {plans && <SubscriptionModal org={org} plans={plans} open={subOpen} onOpenChange={setSubOpen} onDone={updated} />}
      <StatusActionModal org={org} action={statusAction} onClose={() => setStatusAction(null)} onDone={updated} />
      <SupportEntryModal org={org} open={supportOpen} onOpenChange={setSupportOpen} />
      <OpenAsOrganizationModal org={org} open={portalOpen} onOpenChange={setPortalOpen} />
    </>
  );
}
