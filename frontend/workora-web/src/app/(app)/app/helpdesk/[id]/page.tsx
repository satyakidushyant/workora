'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { useSearchParams } from 'next/navigation';
import { use } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { TicketActionButtons } from '@/features/helpdesk/components/ticket-actions';
import { TicketPriorityBadge, TicketStatusBadge } from '@/features/helpdesk/components/ticket-badges';
import { TicketThread } from '@/features/helpdesk/components/ticket-thread';
import { nextStep } from '@/features/helpdesk/format';
import { useTicket } from '@/features/helpdesk/hooks/useHelpdesk';
import { TicketCategory } from '@/features/helpdesk/types';

function TicketPage({ id }: { id: string }) {
  const { data, error, isLoading, mutate } = useTicket(id);
  const fromMine = useSearchParams().get('from') === 'my';
  const isAgent = useHasPermission(Permissions.HelpdeskManage);
  const toQueue = isAgent && !fromMine;

  const back = (
    <Link href={toQueue ? '/app/helpdesk' : '/app/my/helpdesk'} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
      <ArrowLeft className="h-4 w-4" /> {toQueue ? 'Helpdesk' : 'My tickets'}
    </Link>
  );
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{back}<Skeleton className="h-40" /></>;

  const t = data.ticket;
  const handling = t.actions.note || t.actions.resolve;

  return (
    <>
      {back}
      <PageHeader
        title={t.subject}
        description={<span className="flex flex-wrap items-center gap-2"><span className="text-sm text-slate-500">{t.ticketNumber}</span><TicketStatusBadge status={t.status} /><TicketPriorityBadge priority={t.priority} /></span>}
        actions={<TicketActionButtons ticket={t} />}
      />
      {!handling && <p className="-mt-2 mb-4 text-sm text-slate-500">{nextStep(t)}</p>}

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="Conversation" />
          <CardBody>
            <p className="mb-6 whitespace-pre-line rounded-lg bg-slate-50 p-3 text-sm text-slate-800 dark:bg-slate-800/60 dark:text-slate-200">{t.description}</p>
            {t.status === 4 && t.resolutionNotes && (
              <div className="mb-6 rounded-lg border border-emerald-200 bg-emerald-50/60 p-3 text-sm dark:border-emerald-900 dark:bg-emerald-950/30">
                <p className="mb-1 text-xs font-medium text-emerald-700 dark:text-emerald-400">Resolution</p>
                <p className="whitespace-pre-line text-slate-800 dark:text-slate-200">{t.resolutionNotes}</p>
              </div>
            )}
            <TicketThread ticketId={t.id} comments={data.comments} canReply={t.actions.reply} canNote={t.actions.note} />
          </CardBody>
        </Card>
        <Card className="self-start">
          <CardHeader title="Details" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Raised by', value: <span>{t.raisedByName}<span className="block text-xs text-slate-500">{t.raisedByCode}</span></span> },
              { label: 'Category', value: TicketCategory[t.category] },
              { label: 'With', value: t.assigneeName ?? 'Nobody yet' },
              { label: 'Raised', value: formatDate(t.createdAt) },
              ...(t.resolvedAt ? [{ label: 'Resolved', value: formatDate(t.resolvedAt) }] : []),
              ...(t.closedAt ? [{ label: 'Closed', value: formatDate(t.closedAt) }] : []),
            ]} />
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const isAgent = useHasPermission(Permissions.HelpdeskManage);
  if (!isUuid(id)) return <LinkOutOfDate listHref={isAgent ? '/app/helpdesk' : '/app/my/helpdesk'} listLabel={isAgent ? 'Helpdesk' : 'My tickets'} />;
  return <RequirePermission permission={Permissions.HelpdeskView}><TicketPage id={id} /></RequirePermission>;
}
