'use client';

import { Plus } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { cn } from '@workora/shared/lib/utils';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { RaiseTicketModal } from '@/features/helpdesk/components/raise-ticket-modal';
import { TicketPriorityBadge, TicketStatusBadge } from '@/features/helpdesk/components/ticket-badges';
import { ago, isOpen, nextStep } from '@/features/helpdesk/format';
import { useMyTickets } from '@/features/helpdesk/hooks/useHelpdesk';
import { TicketCategory, type MyTicketsView, type Ticket } from '@/features/helpdesk/types';

function MyTickets() {
  const router = useRouter();
  const canRaise = useHasPermission(Permissions.HelpdeskCreate);
  const [view, setView] = useState<MyTicketsView>('raised');
  const [raising, setRaising] = useState(false);
  const raised = useMyTickets('raised');
  const assigned = useMyTickets('assigned');
  const current = view === 'raised' ? raised : assigned;
  const openAssigned = (assigned.data ?? []).filter(isOpen).length;
  const showTabs = (assigned.data?.length ?? 0) > 0;

  const columns: Column<Ticket>[] = [
    { key: 'subject', header: 'Ticket', cell: (t) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{t.subject}</span>
        <span className="block text-xs text-slate-500">{t.ticketNumber} · {TicketCategory[t.category]}{view === 'assigned' ? ` · from ${t.raisedByName}` : ''}</span></span>
    ) },
    { key: 'next', header: view === 'raised' ? 'Where it is' : 'Raised', cell: (t) => view === 'raised'
      ? <span className="text-slate-600 dark:text-slate-300">{nextStep(t)}</span>
      : <span className="whitespace-nowrap text-slate-500">{ago(t.createdAt)}</span> },
    { key: 'prio', header: 'Priority', cell: (t) => <TicketPriorityBadge priority={t.priority} /> },
    { key: 'status', header: 'Status', cell: (t) => <TicketStatusBadge status={t.status} /> },
  ];

  return (
    <>
      <PageHeader title="My tickets"
        description={view === 'raised' ? 'Questions and problems you raised with HR, payroll or IT.' : 'Tickets the helpdesk gave you to handle.'}
        actions={canRaise && <Button onClick={() => setRaising(true)}><Plus className="h-4 w-4" aria-hidden /> Raise a ticket</Button>} />
      {showTabs && (
        <div role="tablist" aria-label="Which tickets" className="mb-4 inline-flex rounded-lg border border-slate-200 p-0.5 dark:border-slate-800">
          {([['raised', 'Raised by me'], ['assigned', `Assigned to me${openAssigned ? ` (${openAssigned})` : ''}`]] as const).map(([v, label]) => (
            <button key={v} type="button" role="tab" aria-selected={view === v} onClick={() => setView(v)}
              className={cn('rounded-full px-3 py-1.5 text-sm', view === v ? 'bg-brand-600 text-white on-brand' : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800')}>
              {label}
            </button>
          ))}
        </div>
      )}
      <Card>
        <DataTable
          columns={columns}
          rows={current.data}
          rowKey={(t) => String(t.id)}
          loading={current.isLoading}
          error={current.error?.message}
          onRetry={() => current.mutate()}
          rowClassName={(t) => (isOpen(t) ? undefined : 'opacity-70')}
          onRowClick={(t) => router.push(`/app/helpdesk/${t.id}?from=my`)}
          empty={<EmptyState title="No tickets" description={view === 'raised' ? 'When something is wrong with your pay, attendance or laptop, raise a ticket here.' : 'Nothing is with you.'} />}
        />
      </Card>
      <RaiseTicketModal open={raising} onOpenChange={setRaising} onRaised={(d) => router.push(`/app/helpdesk/${d.ticket.id}?from=my`)} />
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Helpdesk}>
      <RequirePermission permission={Permissions.HelpdeskView}>
        {linked ? <MyTickets /> : <><PageHeader title="My tickets" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
