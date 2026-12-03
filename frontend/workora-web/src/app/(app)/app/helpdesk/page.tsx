'use client';

import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { cn } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { TicketPriorityBadge, TicketStatusBadge } from '@/features/helpdesk/components/ticket-badges';
import { ago } from '@/features/helpdesk/format';
import { useTicketQueue } from '@/features/helpdesk/hooks/useHelpdesk';
import { TicketCategory, TicketPriority, TicketStatus, type Ticket, type TicketCategoryCode, type TicketPriorityCode, type TicketStatusCode } from '@/features/helpdesk/types';

const PAGE_SIZE = 20;
type Tile = 'unassigned' | 'open' | 'mine';

function Queue() {
  const router = useRouter();
  const [tile, setTile] = useState<Tile | ''>('open');
  const [status, setStatus] = useState('');
  const [category, setCategory] = useState('');
  const [priority, setPriority] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useTicketQueue({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: status ? (Number(status) as TicketStatusCode) : undefined,
    openOnly: (tile === 'open' || tile === 'mine') && !status ? true : undefined,
    unassignedOnly: tile === 'unassigned' || undefined,
    mineOnly: tile === 'mine' || undefined,
    category: category ? (Number(category) as TicketCategoryCode) : undefined,
    priority: priority ? (Number(priority) as TicketPriorityCode) : undefined,
    searchTerm: searchTerm || undefined,
  });
  const counts = data?.counts;
  const tiles: { key: Tile; label: string; value: number | undefined; alert?: boolean }[] = [
    { key: 'unassigned', label: 'Waiting for an agent', value: counts?.unassigned, alert: !!counts?.unassigned },
    { key: 'open', label: 'Open', value: counts?.open },
    { key: 'mine', label: 'With me', value: counts?.assignedToMe },
  ];
  const pickTile = (t: Tile) => { setTile(tile === t ? '' : t); setStatus(''); setPage(1); };

  const columns: Column<Ticket>[] = [
    { key: 'subject', header: 'Ticket', cell: (t) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{t.subject}</span>
        <span className="block text-xs text-slate-500">{t.ticketNumber} · {TicketCategory[t.category]}</span></span>
    ) },
    { key: 'from', header: 'Raised by', cell: (t) => (
      <span><span className="text-slate-900 dark:text-slate-100">{t.raisedByName}</span><span className="block text-xs text-slate-500">{t.raisedByCode}</span></span>
    ) },
    { key: 'who', header: 'With', cell: (t) => t.assigneeName ?? <span className="text-slate-400">Nobody yet</span> },
    { key: 'age', header: 'Raised', cell: (t) => <span className="whitespace-nowrap text-slate-500">{ago(t.createdAt)}</span> },
    { key: 'prio', header: 'Priority', cell: (t) => <TicketPriorityBadge priority={t.priority} /> },
    { key: 'status', header: 'Status', cell: (t) => <TicketStatusBadge status={t.status} /> },
  ];

  return (
    <>
      <PageHeader title="Helpdesk" description="Tickets raised by employees of this company. Take one, or give it to the right person." />
      <CompanyNote />
      <div className="mb-6 grid grid-cols-3 gap-3">
        {tiles.map((t) => {
          const active = tile === t.key;
          return (
            <button key={t.key} type="button" aria-pressed={active} onClick={() => pickTile(t.key)}
              className={cn('rounded-lg border bg-white p-4 text-left transition-colors dark:bg-slate-900',
                active ? 'border-brand-500 ring-1 ring-brand-500' : 'border-slate-200 hover:border-slate-300 dark:border-slate-800')}>
              <span className="block text-sm text-slate-500">{t.label}</span>
              <span className={cn('mt-1 block text-2xl font-semibold tabular-nums', t.alert ? 'text-amber-600 dark:text-amber-400' : 'text-slate-900 dark:text-slate-100')}>{t.value ?? '—'}</span>
            </button>
          );
        })}
      </div>
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="hq-status">
            <Select id="hq-status" className="w-44" value={status} disabled={tile === 'unassigned'}
              onChange={(e) => { setStatus(e.target.value); if (tile === 'open' && e.target.value) setTile(''); setPage(1); }}>
              <option value="">{tile === 'open' || tile === 'mine' ? 'Open' : 'All'}</option>
              {Object.entries(TicketStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Category" htmlFor="hq-cat">
            <Select id="hq-cat" className="w-44" value={category} onChange={(e) => { setCategory(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(TicketCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Priority" htmlFor="hq-prio">
            <Select id="hq-prio" className="w-32" value={priority} onChange={(e) => { setPriority(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(TicketPriority).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="hq-search">
            <Input id="hq-search" className="w-64" placeholder="Number, subject or employee" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(t) => String(t.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          rowClassName={(t) => (t.status === 1 && t.priority === 4 ? 'bg-red-50/60 dark:bg-red-950/30' : undefined)}
          onRowClick={(t) => router.push(`/app/helpdesk/${t.id}`)}
          empty={<EmptyState title="No tickets" description={tile === 'unassigned' ? 'Every ticket has someone on it.' : 'Nothing matches these filters.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.HelpdeskManage}><Queue /></RequirePermission>;
}
