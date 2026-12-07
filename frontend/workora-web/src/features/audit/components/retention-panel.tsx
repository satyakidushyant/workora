'use client';

import { Archive, Download } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import type { ApiResponse } from '@workora/shared/types/api';
import { fileSizeLabel } from '@/features/documents/format';
import { day, keepChoices, shortHash, when } from '../format';
import { useAuditRetention } from '../hooks/useAudit';
import { AuditMessages as Msg } from '../messages';
import { auditService } from '../services/audit.service';
import type { AuditArchive, AuditRetention } from '../types';

const count = (n: number) => n.toLocaleString('en-IN');

/** The keep period (owner may change it and archive now) and the archived months, each downloadable as a zip of two CSV files. */
export function RetentionPanel() {
  const { data, error, isLoading, mutate } = useAuditRetention();
  const [keep, setKeep] = useState<number | null>(null);
  const [saving, setSaving] = useState(false);
  const [confirm, setConfirm] = useState(false);
  const [downloading, setDownloading] = useState<number | null>(null);

  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <Skeleton className="h-64" />;

  const chosen = keep ?? data.keepMonths;
  const apply = async (call: () => Promise<ApiResponse<AuditRetention>>, failed: string) => {
    try {
      const res = await call();
      if (!res.isSuccess || !res.data) throw new ApiError(res.message || failed, 400);
      await mutate(res.data, { revalidate: false });
      setKeep(null);
      toast.success(res.message ?? '');
    } catch (e) {
      toast.error(ApiError.from(e).message || failed);
      throw e;
    }
  };
  const save = async () => {
    setSaving(true);
    try { await apply(() => auditService.saveRetention(chosen), Msg.SaveFailed); } catch { /* reported */ } finally { setSaving(false); }
  };
  const download = async (a: AuditArchive) => {
    setDownloading(a.id);
    try {
      await auditService.downloadArchive(a.id);
      toast.success(Msg.ArchiveDownloaded);
    } catch (e) {
      toast.error(ApiError.from(e).message || Msg.ArchiveFailed);
    } finally {
      setDownloading(null);
    }
  };

  const columns: Column<AuditArchive>[] = [
    { key: 'month', header: Msg.Month, cell: (a) => <span className="text-sm font-medium text-slate-900 dark:text-slate-100">{a.month}</span> },
    { key: 'entries', header: Msg.Entries, cell: (a) => <span className="text-sm tabular-nums">{count(a.entries)}</span> },
    { key: 'signins', header: Msg.SignIns, cell: (a) => <span className="text-sm tabular-nums">{count(a.signIns)}</span> },
    { key: 'size', header: Msg.Size, cell: (a) => <span className="text-sm tabular-nums">{fileSizeLabel(a.sizeBytes)}</span> },
    { key: 'sha', header: Msg.Checksum, cell: (a) => <code className="text-xs text-slate-500" title={a.sha256}>{shortHash(a.sha256)}</code> },
    { key: 'at', header: Msg.ArchivedOn, cell: (a) => <span className="whitespace-nowrap text-sm tabular-nums">{when(a.archivedAt)}</span> },
    { key: 'get', header: '', cell: (a) => (
      <Button variant="ghost" size="sm" loading={downloading === a.id} onClick={() => download(a)}>
        <Download className="h-4 w-4" aria-hidden /> {Msg.DownloadZip}
      </Button>
    ) },
  ];

  return (
    <div className="space-y-4">
      <Card>
        <CardHeader title={Msg.KeepTitle} description={Msg.KeepIntro} />
        <div className="flex flex-wrap items-end gap-3 p-4">
          <Field label={Msg.KeepFor} htmlFor="ar-keep" hint={data.canManage ? undefined : Msg.OwnerOnly}>
            <Select id="ar-keep" className="w-56" value={chosen} disabled={!data.canManage} onChange={(e) => setKeep(Number(e.target.value))}>
              {keepChoices(data.minMonths, data.maxMonths, data.keepMonths).map((n) => <option key={n} value={n}>{Msg.Months(n)}</option>)}
            </Select>
          </Field>
          {data.canManage && (
            <div className="flex gap-2 pb-0.5">
              <Button loading={saving} disabled={chosen === data.keepMonths} onClick={save}>{Msg.Save}</Button>
              <Button variant="secondary" disabled={data.dueMonths === 0 || chosen !== data.keepMonths} onClick={() => setConfirm(true)}>
                <Archive className="h-4 w-4" aria-hidden /> {Msg.ArchiveNow}
              </Button>
            </div>
          )}
        </div>
        <ul className="space-y-1 border-t border-slate-100 px-4 py-3 text-sm text-slate-600 dark:border-slate-800 dark:text-slate-400">
          <li>{Msg.ArchiveBefore(day(data.archiveBefore))}</li>
          <li>{data.oldestEntry ? Msg.Oldest(day(data.oldestEntry)) : Msg.EmptyLog}</li>
          <li className="font-medium text-slate-900 dark:text-slate-100">{Msg.Due(data.dueMonths)}</li>
        </ul>
      </Card>
      <Card>
        <CardHeader title={Msg.Archives} />
        <DataTable columns={columns} rows={data.archives} rowKey={(a) => String(a.id)} empty={<EmptyState title={Msg.NoArchives} />} />
      </Card>
      <ConfirmModal open={confirm} onOpenChange={setConfirm} title={Msg.ArchiveNowTitle} description={Msg.ArchiveNowText} confirmLabel={Msg.ArchiveNow} danger
        onConfirm={() => apply(() => auditService.runArchive(), Msg.RunFailed)} />
    </div>
  );
}
