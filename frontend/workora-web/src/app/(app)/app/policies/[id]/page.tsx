'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { use } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { AcknowledgeCard } from '@/features/policies/components/acknowledge-card';
import { AckReport } from '@/features/policies/components/ack-report';
import { AckProgress, PolicyStatusBadge } from '@/features/policies/components/badges';
import { DraftEditor } from '@/features/policies/components/draft-editor';
import { PolicyActionButtons } from '@/features/policies/components/policy-actions';
import { PolicyText } from '@/features/policies/components/policy-text';
import { VersionHistory } from '@/features/policies/components/version-history';
import { usePolicy } from '@/features/policies/hooks/usePolicies';
import { PolicyCategory } from '@/features/policies/types';

function PolicyPage({ id }: { id: string }) {
  const { data: p, error, isLoading, mutate } = usePolicy(id);
  const canManage = useHasPermission(Permissions.PoliciesManage);

  const back = (
    <Link href="/app/policies" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
      <ArrowLeft className="h-4 w-4" /> Policies
    </Link>
  );
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !p) return <>{back}<Skeleton className="h-40" /></>;

  const current = p.current;
  return (
    <>
      {back}
      <PageHeader title={p.title}
        description={<span className="flex flex-wrap items-center gap-2"><span className="text-sm text-slate-500">{PolicyCategory[p.category]}</span>
          {canManage && <PolicyStatusBadge status={p.status} />}</span>}
        actions={<PolicyActionButtons policy={p} />} />
      {p.status === 3 && <div className="mb-4"><Alert tone="warning" title="Archived">Employees do not see it. Publish it again to bring it back.</Alert></div>}

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          {!canManage && <AcknowledgeCard policy={p} />}
          {p.draft && <DraftEditor policy={p} />}
          {current && (
            <Card>
              <CardHeader title={`Version ${current.number}`}
                description={`In force from ${formatDate(current.effectiveDate)}${current.changeNote && current.number > 1 ? ` · ${current.changeNote}` : ''}`} />
              <CardBody><PolicyText version={current} /></CardBody>
            </Card>
          )}
          {canManage && current && p.requiresAcknowledgment && p.status === 2 && <AckReport policy={p} />}
        </div>
        <div className="space-y-6">
          <Card>
            <CardHeader title="Details" />
            <CardBody className="space-y-4">
              {p.summary && <p className="text-sm text-slate-600 dark:text-slate-300">{p.summary}</p>}
              <DefinitionList items={[
                { label: 'Acknowledgment', value: p.requiresAcknowledgment ? 'Every employee confirms each version' : 'Not asked' },
                ...(current ? [
                  { label: 'In force', value: `Version ${current.number}, from ${formatDate(current.effectiveDate)}` },
                  ...(current.publishedAt ? [{ label: 'Published', value: `${formatDate(current.publishedAt)}${current.publishedByName ? ` by ${current.publishedByName}` : ''}` }] : []),
                ] : [{ label: 'In force', value: 'Not published yet' }]),
                ...(canManage && p.acknowledged != null && p.audience != null
                  ? [{ label: 'Acknowledged', value: <AckProgress acknowledged={p.acknowledged} audience={p.audience} /> }] : []),
              ]} />
              {canManage && <AcknowledgeCard policy={p} />}
            </CardBody>
          </Card>
          {p.history.length > 0 && (
            <Card>
              <CardHeader title="Versions" />
              <CardBody><VersionHistory policy={p} /></CardBody>
            </Card>
          )}
        </div>
      </div>
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  if (!isUuid(id)) return <LinkOutOfDate listHref="/app/policies" listLabel="Policies" />;
  return <RequirePermission permission={Permissions.PoliciesView}><PolicyPage id={id} /></RequirePermission>;
}
