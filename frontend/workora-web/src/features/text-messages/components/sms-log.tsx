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
import { showNumber, statusTone } from '../format';
import { useTextMessages } from '../hooks/useTextMessages';
import { SmsMessages as Msg, kindLabels, statusLabels } from '../messages';
import { textMessagesService } from '../services/text-messages.service';
import { SmsStatuses, type OutboundSms, type SmsStatusCode } from '../types';

const PAGE_SIZE = 25;

/** Every text from the company, newest first, without its words; a failed one can be sent again. */
export function SmsLog() {
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [retrying, setRetrying] = useState<number | null>(null);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useTextMessages({
    status: status ? (Number(status) as SmsStatusCode) : undefined, searchTerm: searchTerm || undefined, pageNumber: page, pageSize: PAGE_SIZE,
  });
  const reset = <T,>(set: (v: T) => void) => (v: T) => { set(v); setPage(1); };

  const retry = async (s: OutboundSms) => {
    setRetrying(s.id);
    try {
      const res = await textMessagesService.retry(s.id);
      if (!res.isSuccess) throw new ApiError(res.message || Msg.RetryFailed, 400);
      toast.success(res.message ?? '');
      await mutate();
    } catch (err) {
      toast.error(ApiError.from(err).message || Msg.RetryFailed);
    } finally {
      setRetrying(null);
    }
  };

  const columns: Column<OutboundSms>[] = [
    { key: 'queued', header: Msg.Queued, cell: (s) => <span className="whitespace-nowrap text-sm tabular-nums">{when(s.queuedAt)}</span> },
    { key: 'to', header: Msg.To, cell: (s) => (
      <span className="text-sm">{s.toName && <span className="block font-medium text-slate-900 dark:text-slate-100">{s.toName}</span>}
        <span className="whitespace-nowrap tabular-nums text-slate-600 dark:text-slate-400">{showNumber(s.to)}</span></span>
    ) },
    { key: 'about', header: Msg.About, cell: (s) => (
      <span className="text-sm"><span className="block text-xs text-slate-500">{kindLabels[s.kind] ?? s.kind}</span>
        <span className="block max-w-xs truncate" title={s.title}>{s.title}</span></span>
    ) },
    { key: 'status', header: Msg.Status, cell: (s) => (
      <span className="text-sm"><Badge tone={statusTone(s.status)}>{statusLabels[s.status] ?? s.status}</Badge>
        <span className="mt-0.5 block text-xs text-slate-500">
          {s.sentAt ? Msg.SentOn(when(s.sentAt)) : s.nextAttemptAt ? Msg.NextTry(when(s.nextAttemptAt)) : null}
        </span>
        {s.lastError && s.status !== SmsStatuses.Sent && <span className="block max-w-xs truncate text-xs text-red-600" title={s.lastError}>{s.lastError}</span>}</span>
    ) },
    { key: 'tries', header: Msg.Attempts, cell: (s) => <span className="text-sm tabular-nums">{s.attempts}</span> },
    { key: 'retry', header: '', cell: (s) => s.canRetry && (
      <Button variant="ghost" size="sm" loading={retrying === s.id} onClick={() => retry(s)}><RefreshCw className="h-4 w-4" aria-hidden /> {Msg.Retry}</Button>
    ) },
  ];

  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label={Msg.Status} htmlFor="sl-status">
          <Select id="sl-status" className="w-40" value={status} onChange={(e) => reset(setStatus)(e.target.value)}>
            <option value="">{Msg.AnyStatus}</option>
            {[1, 2, 3].map((s) => <option key={s} value={s}>{statusLabels[s]}</option>)}
          </Select>
        </Field>
        <Field label={Msg.Search} htmlFor="sl-search">
          <Input id="sl-search" className="w-64" maxLength={100} placeholder={Msg.SearchPlaceholder} value={search} onChange={(e) => reset(setSearch)(e.target.value)} />
        </Field>
        {data && <span className="ml-auto pb-2 text-sm text-slate-500">{Msg.Total(data.totalCount)}</span>}
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(s) => String(s.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        empty={<EmptyState title={Msg.NoTexts} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      <p className="border-t border-slate-100 px-4 py-3 text-xs text-slate-500 dark:border-slate-800">{Msg.BodiesNote}</p>
    </Card>
  );
}
