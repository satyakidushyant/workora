'use client';

import { RefreshCw } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { when } from '@/features/audit/format';
import { statusTone } from '../format';
import { useEmails } from '../hooks/useEmails';
import { EmailMessages as Msg, kindLabels, statusLabels } from '../messages';
import { emailsService } from '../services/emails.service';
import type { EmailStatusCode, OutboundEmail } from '../types';

const PAGE_SIZE = 25;

/** Every email from the company, newest first, without its text; a failed one can be sent again. */
export function EmailLog() {
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [retrying, setRetrying] = useState<number | null>(null);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useEmails({
    status: status ? (Number(status) as EmailStatusCode) : undefined, searchTerm: searchTerm || undefined, pageNumber: page, pageSize: PAGE_SIZE,
  });
  const reset = <T,>(set: (v: T) => void) => (v: T) => { set(v); setPage(1); };

  const retry = async (e: OutboundEmail) => {
    setRetrying(e.id);
    try {
      const res = await emailsService.retry(e.id);
      if (!res.isSuccess) throw new ApiError(res.message || Msg.RetryFailed, 400);
      toast.success(res.message ?? '');
      await mutate();
    } catch (err) {
      toast.error(ApiError.from(err).message || Msg.RetryFailed);
    } finally {
      setRetrying(null);
    }
  };

  const columns: Column<OutboundEmail>[] = [
    { key: 'queued', header: Msg.Queued, cell: (e) => <span className="whitespace-nowrap text-sm tabular-nums">{when(e.queuedAt)}</span> },
    { key: 'to', header: Msg.To, cell: (e) => (
      <span className="text-sm">{e.toName && <span className="block font-medium text-slate-900 dark:text-slate-100">{e.toName}</span>}
        <span className="break-all text-slate-600 dark:text-slate-400">{e.to}</span></span>
    ) },
    { key: 'kind', header: Msg.Kind, cell: (e) => (
      <span className="text-sm"><span className="block text-xs text-slate-500">{kindLabels[e.kind] ?? e.kind}</span>
        <span className="block max-w-xs truncate" title={e.subject}>{e.subject}</span></span>
    ) },
    { key: 'status', header: Msg.Status, cell: (e) => (
      <span className="text-sm"><Badge tone={statusTone(e.status)}>{statusLabels[e.status] ?? e.status}</Badge>
        <span className="mt-0.5 block text-xs text-slate-500">
          {e.sentAt ? Msg.SentOn(when(e.sentAt)) : e.nextAttemptAt ? Msg.NextTry(when(e.nextAttemptAt)) : null}
        </span>
        {e.lastError && e.status !== 2 && <span className="block max-w-xs truncate text-xs text-red-600" title={e.lastError}>{e.lastError}</span>}</span>
    ) },
    { key: 'tries', header: Msg.Attempts, cell: (e) => <span className="text-sm tabular-nums">{e.attempts}</span> },
    { key: 'retry', header: '', cell: (e) => e.canRetry && (
      <Button variant="ghost" size="sm" loading={retrying === e.id} onClick={() => retry(e)}><RefreshCw className="h-4 w-4" aria-hidden /> {Msg.Retry}</Button>
    ) },
  ];

  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label={Msg.Status} htmlFor="el-status">
          <Select id="el-status" className="w-40" value={status} onChange={(e) => reset(setStatus)(e.target.value)}>
            <option value="">{Msg.AnyStatus}</option>
            {[1, 2, 3].map((s) => <option key={s} value={s}>{statusLabels[s]}</option>)}
          </Select>
        </Field>
        <Field label={Msg.Search} htmlFor="el-search">
          <Input id="el-search" className="w-64" maxLength={100} placeholder={Msg.SearchPlaceholder} value={search} onChange={(e) => reset(setSearch)(e.target.value)} />
        </Field>
        {data && <span className="ml-auto pb-2 text-sm text-slate-500">{Msg.Total(data.totalCount)}</span>}
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(e) => String(e.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        empty={<EmptyState title={Msg.NoEmails} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      <p className="border-t border-slate-100 px-4 py-3 text-xs text-slate-500 dark:border-slate-800">{Msg.BodiesNote}</p>
    </Card>
  );
}
