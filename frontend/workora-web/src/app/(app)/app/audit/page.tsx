'use client';

import { subDays } from 'date-fns';
import { Download, X } from 'lucide-react';
import { useSearchParams } from 'next/navigation';
import { Suspense, useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { EntryModal } from '@/features/audit/components/entry-modal';
import { RetentionPanel } from '@/features/audit/components/retention-panel';
import { actionLabel, actionTone, browserOf, changeSummary, recordNumber, tabFromQuery, when, words } from '@/features/audit/format';
import { useAuditLogs, useAuditOptions, useSignIns } from '@/features/audit/hooks/useAudit';
import { AuditMessages as Msg } from '@/features/audit/messages';
import { auditService } from '@/features/audit/services/audit.service';
import type { AuditEntry, SignIn } from '@/features/audit/types';
import { dayOf } from '@/features/field/format';

const PAGE_SIZE = 25;
type Tab = 'changes' | 'signins' | 'archive';
const tabLabels: Record<Tab, string> = { changes: Msg.Changes, signins: Msg.SignIns, archive: Msg.Archive };

function useRange() {
  const today = dayOf(new Date());
  const [from, setFrom] = useState(dayOf(subDays(new Date(), 6)));
  const [to, setTo] = useState(today);
  return { today, from, to, setFrom, setTo };
}

function Changes({ initialRecord }: { initialRecord: { name: string; id: string } | null }) {
  const { today, from, to, setFrom, setTo } = useRange();
  const [entityName, setEntityName] = useState('');
  const [action, setAction] = useState('');
  const [userId, setUserId] = useState('');
  const [search, setSearch] = useState('');
  const [companyOnly, setCompanyOnly] = useState(false);
  const [record, setRecord] = useState<{ name: string; id: string } | null>(initialRecord);
  const [page, setPage] = useState(1);
  const [open, setOpen] = useState<AuditEntry | null>(null);
  const [busy, setBusy] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const { data: options } = useAuditOptions();
  // A record's history shows every date; the other filters still apply.
  const query = {
    from: record ? undefined : from, to: record ? undefined : to,
    entityName: record?.name ?? (entityName || undefined), entityId: record?.id,
    action: action || undefined, userId: userId || undefined, searchTerm: searchTerm || undefined,
    currentCompanyOnly: companyOnly, pageNumber: page, pageSize: PAGE_SIZE,
  };
  const { data, error, isLoading, mutate } = useAuditLogs(query);
  const reset = <T,>(set: (v: T) => void) => (v: T) => { set(v); setPage(1); };

  const download = async () => {
    setBusy(true);
    try {
      await auditService.download(query);
      toast.success(Msg.Downloaded);
    } catch (e) {
      toast.error(ApiError.from(e).message || Msg.DownloadFailed);
    } finally {
      setBusy(false);
    }
  };

  const columns: Column<AuditEntry>[] = [
    { key: 'when', header: Msg.When, cell: (e) => <span className="whitespace-nowrap text-sm tabular-nums">{when(e.at)}</span> },
    { key: 'by', header: Msg.By, cell: (e) => (
      <span className="text-sm"><span className="break-all">{e.actorEmail ?? Msg.System}</span>
        {e.viaSupport && <Badge tone="warning" className="ml-1">{Msg.Support}</Badge>}</span>
    ) },
    { key: 'action', header: Msg.Action, cell: (e) => <Badge tone={actionTone(e.action)}>{actionLabel(e.action)}</Badge> },
    { key: 'record', header: Msg.Record, cell: (e) => (
      <span className="text-sm"><span className="font-medium text-slate-900 dark:text-slate-100">{words(e.entityName)}</span>
        {recordNumber(e.entityId) && <span className="ml-1 text-xs text-slate-500">#{recordNumber(e.entityId)}</span>}</span>
    ) },
    { key: 'what', header: Msg.What, cell: (e) => <span className="block max-w-sm truncate text-sm text-slate-600 dark:text-slate-400">{changeSummary(e, Msg.More)}</span> },
  ];

  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        {record ? (
          <div className="flex items-center gap-2 pb-2 text-sm">
            <span className="font-medium text-slate-900 dark:text-slate-100">{Msg.HistoryOf(words(record.name), recordNumber(record.id))}</span>
            <Button variant="ghost" size="sm" onClick={() => reset(setRecord)(null)}><X className="h-4 w-4" aria-hidden /> {Msg.ClearHistory}</Button>
          </div>
        ) : (
          <>
            <Field label={Msg.From} htmlFor="au-from"><Input id="au-from" type="date" className="w-40" max={to} value={from} onChange={(e) => e.target.value && reset(setFrom)(e.target.value)} /></Field>
            <Field label={Msg.To} htmlFor="au-to"><Input id="au-to" type="date" className="w-40" min={from} max={today} value={to} onChange={(e) => e.target.value && reset(setTo)(e.target.value)} /></Field>
            <Field label={Msg.Record} htmlFor="au-record">
              <Select id="au-record" className="w-48" value={entityName} onChange={(e) => reset(setEntityName)(e.target.value)}>
                <option value="">{Msg.AnyRecord}</option>
                {options?.entityNames.map((n) => <option key={n} value={n}>{words(n)}</option>)}
              </Select>
            </Field>
          </>
        )}
        <Field label={Msg.Action} htmlFor="au-action">
          <Select id="au-action" className="w-40" value={action} onChange={(e) => reset(setAction)(e.target.value)}>
            <option value="">{Msg.AnyAction}</option>
            {options?.actions.map((a) => <option key={a} value={a}>{actionLabel(a)}</option>)}
          </Select>
        </Field>
        <Field label={Msg.Person} htmlFor="au-person">
          <Select id="au-person" className="w-56" value={userId} onChange={(e) => reset(setUserId)(e.target.value)}>
            <option value="">{Msg.Anyone}</option>
            {options?.users.map((u) => <option key={u.id} value={u.id}>{u.email}</option>)}
          </Select>
        </Field>
        <Field label={Msg.Search} htmlFor="au-search"><Input id="au-search" className="w-56" maxLength={100} placeholder={Msg.SearchPlaceholder} value={search} onChange={(e) => reset(setSearch)(e.target.value)} /></Field>
        <div className="pb-2"><Checkbox id="au-company" label={Msg.ThisCompanyOnly} checked={companyOnly} onChange={(e) => reset(setCompanyOnly)(e.target.checked)} /></div>
        <div className="ml-auto flex items-center gap-3 pb-1">
          {data && <span className="text-sm text-slate-500">{Msg.Total(data.totalCount)}</span>}
          <Button variant="secondary" loading={busy} disabled={!data?.totalCount} onClick={download}><Download className="h-4 w-4" aria-hidden /> {Msg.Excel}</Button>
        </div>
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(e) => String(e.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        onRowClick={setOpen} empty={<EmptyState title={Msg.NoEntries} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      <EntryModal entry={open} onOpenChange={(v) => !v && setOpen(null)}
        onHistory={(name, id) => { setOpen(null); setRecord({ name, id }); setPage(1); }} />
    </Card>
  );
}

function SignIns() {
  const { today, from, to, setFrom, setTo } = useRange();
  const [result, setResult] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useSignIns({
    from, to, success: result === '' ? undefined : result === 'ok', searchTerm: searchTerm || undefined, pageNumber: page, pageSize: PAGE_SIZE,
  });
  const reset = <T,>(set: (v: T) => void) => (v: T) => { set(v); setPage(1); };
  const columns: Column<SignIn>[] = [
    { key: 'when', header: Msg.When, cell: (s) => <span className="whitespace-nowrap text-sm tabular-nums">{when(s.at)}</span> },
    { key: 'email', header: Msg.Email, cell: (s) => <span className="break-all text-sm">{s.email}</span> },
    { key: 'result', header: Msg.Result, cell: (s) => <Badge tone={s.isSuccess ? 'success' : 'danger'}>{s.isSuccess ? Msg.Succeeded : Msg.Failed}</Badge> },
    { key: 'reason', header: Msg.Reason, cell: (s) => <span className="text-sm text-slate-600 dark:text-slate-400">{s.isSuccess ? '—' : s.details ?? '—'}</span> },
    { key: 'ip', header: Msg.IpAddress, cell: (s) => <span className="text-sm tabular-nums">{s.ipAddress}</span> },
    { key: 'browser', header: Msg.Browser, cell: (s) => <span className="text-sm" title={s.userAgent}>{browserOf(s.userAgent)}</span> },
  ];
  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label={Msg.From} htmlFor="si-from"><Input id="si-from" type="date" className="w-40" max={to} value={from} onChange={(e) => e.target.value && reset(setFrom)(e.target.value)} /></Field>
        <Field label={Msg.To} htmlFor="si-to"><Input id="si-to" type="date" className="w-40" min={from} max={today} value={to} onChange={(e) => e.target.value && reset(setTo)(e.target.value)} /></Field>
        <Field label={Msg.Result} htmlFor="si-result">
          <Select id="si-result" className="w-40" value={result} onChange={(e) => reset(setResult)(e.target.value)}>
            <option value="">{Msg.AnyResult}</option>
            <option value="ok">{Msg.Succeeded}</option>
            <option value="failed">{Msg.Failed}</option>
          </Select>
        </Field>
        <Field label={Msg.Search} htmlFor="si-search"><Input id="si-search" className="w-56" maxLength={100} placeholder={Msg.SignInSearchPlaceholder} value={search} onChange={(e) => reset(setSearch)(e.target.value)} /></Field>
        {data && (
          <span className="ml-auto pb-2 text-sm text-slate-500">{Msg.Total(data.totalCount)}
            {data.failed > 0 && <Badge tone="danger" className="ml-2">{Msg.FailedCount(data.failed)}</Badge>}</span>
        )}
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(s) => String(s.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        empty={<EmptyState title={Msg.NoSignIns} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}

function AuditLog() {
  // Alerts and record pages link here with ?tab=signins or ?entity=Employee&id=<its id>.
  const params = useSearchParams();
  const entity = params.get('entity');
  const entityId = params.get('id');
  const initialRecord = entity && entityId ? { name: entity, id: entityId } : null;
  const [tab, setTab] = useState<Tab>(() => (initialRecord ? 'changes' : tabFromQuery(params.get('tab'))));
  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description} />
      <div role="tablist" className="mb-4 inline-flex rounded-md border border-slate-200 p-0.5 dark:border-slate-800">
        {(['changes', 'signins', 'archive'] as const).map((t) => (
          <button key={t} type="button" role="tab" aria-selected={tab === t} onClick={() => setTab(t)}
            className={cn('rounded-full px-3 py-1.5 text-sm font-medium', tab === t ? 'bg-brand-600 text-white on-brand' : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800')}>
            {tabLabels[t]}
          </button>
        ))}
      </div>
      {tab === 'changes' ? <Changes initialRecord={initialRecord} /> : tab === 'signins' ? <SignIns /> : <RetentionPanel />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.AuditView}><Suspense><AuditLog /></Suspense></RequirePermission>;
}
