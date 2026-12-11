'use client';

import { format, parseISO, subDays } from 'date-fns';
import { BatteryMedium, MapPin } from 'lucide-react';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { SegmentedControl } from '@workora/shared/components/ui/controls';
import { Field, Input } from '@workora/shared/components/ui/input';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { cn } from '@workora/shared/lib/utils';
import { useSessionStore } from '@workora/shared/store/session.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { DayModal } from '@/features/field/components/day-modal';
import { TeamMap } from '@/features/field/components/team-map';
import { TravelReport } from '@/features/field/components/travel-allowance';
import { dayOf, duration, formatKm, mapLink, seenAgo, timeOf } from '@/features/field/format';
import { useFieldBoard, useFieldVisits } from '@/features/field/hooks/useField';
import { FieldMessages as Msg } from '@/features/field/messages';
import type { FieldPerson, FieldVisit } from '@/features/field/types';

const PAGE_SIZE = 20;
type Tab = 'board' | 'map' | 'visits' | 'travel';

function Board({ date, all, onOpen }: { date: string; all: boolean; onOpen: (p: { id: number; name: string }, date: string) => void }) {
  const { data, error, isLoading, mutate } = useFieldBoard(date, all);
  const now = new Date();
  const columns: Column<FieldPerson>[] = [
    { key: 'name', header: Msg.Employee, cell: (p) => (
      <span className="flex items-center gap-2"><span className={cn('h-2 w-2 shrink-0 rounded-full', p.online ? 'bg-emerald-500' : 'bg-slate-300 dark:bg-slate-600')}
        aria-label={p.online ? Msg.Online : Msg.Offline} role="img" />
        <span><span className="font-medium text-slate-900 dark:text-slate-100">{p.employeeName}</span><span className="block text-xs text-slate-500">{p.employeeCode}</span></span></span>
    ) },
    ...(all ? [{ key: 'company', header: Msg.Company, cell: (p: FieldPerson) => <span className="text-sm">{p.companyName ?? '—'}</span> }] : []),
    { key: 'visit', header: Msg.OnVisit, cell: (p) => (p.openVisitClient ? <Badge tone="success">{Msg.At(p.openVisitClient)}</Badge> : <span className="text-sm text-slate-400">—</span>) },
    { key: 'seen', header: Msg.LastSeen, cell: (p) => (
      <span className="whitespace-nowrap text-sm">{seenAgo(p.lastSeenAt, now)}
        <a href={mapLink(p.lastLatitude, p.lastLongitude)} target="_blank" rel="noopener noreferrer" onClick={(e) => e.stopPropagation()}
          className="ml-2 inline-flex items-center gap-1 text-xs text-brand-600 hover:underline"><MapPin className="h-3 w-3" aria-hidden />{Msg.OpenMap}</a></span>
    ) },
    { key: 'visits', header: Msg.Visits, cell: (p) => <span className="tabular-nums">{p.visits}</span> },
    { key: 'km', header: Msg.Km, cell: (p) => <span className="tabular-nums">{formatKm(p.km)}</span> },
    { key: 'battery', header: Msg.Battery, cell: (p) => (p.battery == null ? <span className="text-slate-400">—</span>
      : <span className={cn('inline-flex items-center gap-1 tabular-nums text-sm', p.battery <= 15 && 'text-red-600')}><BatteryMedium className="h-4 w-4" aria-hidden />{p.battery}%</span>) },
  ];
  const tiles = [
    { label: Msg.PeopleCount, value: data?.people.length },
    { label: Msg.OnlineCount, value: data?.online },
    { label: Msg.OnVisitCount, value: data?.onVisit },
    { label: Msg.Km, value: data ? formatKm(data.km) : undefined },
  ];
  return (
    <>
      <div className="mb-6 grid grid-cols-2 gap-3 lg:grid-cols-4">
        {tiles.map((t) => (
          <Card key={t.label} className="p-4"><span className="block text-sm text-slate-500">{t.label}</span>
            <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{t.value ?? '—'}</span></Card>
        ))}
      </div>
      <Card>
        <DataTable columns={columns} rows={data?.people} rowKey={(p) => `${p.companyUuid ?? ''}-${p.employeeId}`} loading={isLoading} error={error?.message}
          onRetry={() => mutate()} onRowClick={(p) => onOpen({ id: p.employeeId, name: p.employeeName }, date)}
          empty={<EmptyState title={Msg.NobodyOut} />} />
      </Card>
    </>
  );
}

function Visits({ onOpen }: { onOpen: (p: { id: number; name: string }, date: string) => void }) {
  const today = dayOf(new Date());
  const [from, setFrom] = useState(dayOf(subDays(new Date(), 6)));
  const [to, setTo] = useState(today);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useFieldVisits({ from, to, searchTerm: searchTerm || undefined, pageNumber: page, pageSize: PAGE_SIZE });
  const columns: Column<FieldVisit>[] = [
    { key: 'when', header: Msg.Date, cell: (v) => <span className="whitespace-nowrap text-sm">{format(parseISO(v.checkInAt), 'd MMM')}<span className="block text-xs text-slate-500">{timeOf(v.checkInAt)}–{v.checkOutAt ? timeOf(v.checkOutAt) : '…'}</span></span> },
    { key: 'who', header: Msg.Employee, cell: (v) => <span className="text-sm">{v.employeeName}<span className="block text-xs text-slate-500">{v.employeeCode}</span></span> },
    { key: 'client', header: Msg.Client, cell: (v) => (
      <span className="block max-w-md"><span className="font-medium text-slate-900 dark:text-slate-100">{v.clientName}</span>
        <span className="block text-xs text-slate-500">{v.purpose}{v.notes ? ` · ${v.notes}` : ''}</span></span>
    ) },
    { key: 'time', header: 'Time', cell: (v) => (v.isOpen ? <Badge tone="success">{Msg.Open}</Badge> : <span className="whitespace-nowrap text-sm">{duration(v.checkInAt, v.checkOutAt!)}</span>) },
    { key: 'km', header: Msg.Km, cell: (v) => <span className="tabular-nums text-sm">{formatKm(v.km)}</span> },
  ];
  const reset = <T,>(set: (v: T) => void) => (v: T) => { set(v); setPage(1); };
  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label={Msg.From} htmlFor="fv-from"><Input id="fv-from" type="date" className="w-40" max={to} value={from} onChange={(e) => e.target.value && reset(setFrom)(e.target.value)} /></Field>
        <Field label={Msg.To} htmlFor="fv-to"><Input id="fv-to" type="date" className="w-40" min={from} max={today} value={to} onChange={(e) => e.target.value && reset(setTo)(e.target.value)} /></Field>
        <Field label={Msg.Search} htmlFor="fv-search"><Input id="fv-search" className="w-64" placeholder={Msg.SearchPlaceholder} value={search} onChange={(e) => reset(setSearch)(e.target.value)} /></Field>
        {data && <span className="ml-auto pb-2 text-sm text-slate-500">{Msg.Total(data.totalCount, formatKm(data.km))}</span>}
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(v) => String(v.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        onRowClick={(v) => onOpen({ id: v.employeeId, name: v.employeeName }, dayOf(parseISO(v.checkInAt)))} empty={<EmptyState title={Msg.NoMatches} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}

function FieldTeam() {
  const today = dayOf(new Date());
  const [tab, setTab] = useState<Tab>('board');
  const [date, setDate] = useState(today);
  const manyCompanies = useSessionStore((s) => (s.me?.companies.length ?? 0) > 1);
  const [scope, setScope] = useState<'one' | 'all'>('one');
  const all = manyCompanies && scope === 'all';
  const [open, setOpen] = useState<{ person: { id: number; name: string }; date: string } | null>(null);
  const { data } = useFieldBoard(date, all);
  const show = (person: { id: number; name: string }, d: string) => setOpen({ person, date: d });
  return (
    <>
      <PageHeader title={Msg.TeamTitle} description={data && !data.canManage ? Msg.TeamDescriptionMine : Msg.TeamDescriptionAll} />
      <CompanyNote />
      <div className="mb-4 flex flex-wrap items-end gap-3">
        <div role="tablist" className="inline-flex rounded-md border border-slate-200 p-0.5 dark:border-slate-800">
          {(['board', 'map', 'visits', 'travel'] as const).map((t) => (
            <button key={t} type="button" role="tab" aria-selected={tab === t} onClick={() => setTab(t)}
              className={cn('rounded-full px-3 py-1.5 text-sm font-medium', tab === t ? 'bg-brand-600 text-white on-brand' : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800')}>
              {t === 'board' ? Msg.Board : t === 'map' ? Msg.MapTab : t === 'visits' ? Msg.VisitList : Msg.TravelTab}
            </button>
          ))}
        </div>
        {(tab === 'board' || tab === 'map') && manyCompanies && (
          <SegmentedControl label={Msg.Whose} value={scope} onChange={setScope} className="mb-0.5"
            options={[{ value: 'one', label: Msg.ThisCompany }, { value: 'all', label: Msg.AllMyCompanies }]} />
        )}
        {(tab === 'board' || tab === 'map') && (
          <Field label={Msg.Date} htmlFor="fb-date"><Input id="fb-date" type="date" className="w-44" max={today} value={date} onChange={(e) => setDate(e.target.value || today)} /></Field>
        )}
      </div>
      {tab === 'board' ? <Board date={date} all={all} onOpen={show} />
        : tab === 'map' ? <Card className="p-2"><TeamMap people={data?.people ?? []} showCompany={all} onOpen={(p) => show({ id: p.employeeId, name: p.employeeName }, date)} /></Card>
        : tab === 'visits' ? <Visits onOpen={show} /> : <TravelReport />}
      <DayModal person={open?.person ?? null} date={open?.date ?? date} onOpenChange={(v) => !v && setOpen(null)} />
    </>
  );
}

export default function Page() {
  return (
    <RequireModule module={ModuleCodes.FieldTracking}>
      <RequirePermission permission={Permissions.FieldView}><FieldTeam /></RequirePermission>
    </RequireModule>
  );
}
