'use client';

import Link from 'next/link';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { actionLabel, actionTone, changeSummary, historyHref, when } from '../format';
import { useRecordHistory } from '../hooks/useAudit';
import { AuditMessages as Msg } from '../messages';
import type { AuditEntry } from '../types';
import { EntryModal } from './entry-modal';

const SHOWN = 10;

/** A record's own history from the audit log, on its page; only for people who may read the audit log. */
export function RecordHistory({ entityName, entityId, className }: { entityName: string; entityId: string | number; className?: string }) {
  const canView = useHasPermission(Permissions.AuditView);
  if (!canView) return null;
  return <HistoryCard entityName={entityName} entityId={String(entityId)} className={className} />;
}

function HistoryCard({ entityName, entityId, className }: { entityName: string; entityId: string; className?: string }) {
  const { data, error, isLoading, mutate } = useRecordHistory(entityName, entityId);
  const [open, setOpen] = useState<AuditEntry | null>(null);
  const entries = data ?? [];

  return (
    <Card className={className}>
      <CardHeader title={Msg.HistoryTitle} description={Msg.HistoryDescription}
        actions={<Link href={historyHref(entityName, entityId)} className="text-sm font-medium text-brand-600 hover:underline">{Msg.OpenInAuditLog}</Link>} />
      <CardBody>
        {error ? <ErrorState message={error.message} onRetry={() => mutate()} />
          : isLoading ? <div className="space-y-2"><Skeleton className="h-8" /><Skeleton className="h-8" /></div>
          : entries.length === 0 ? <p className="text-sm text-slate-500">{Msg.NoHistory}</p>
          : (
            <>
              <ul className="divide-y divide-slate-100 dark:divide-slate-800">
                {entries.slice(0, SHOWN).map((e) => (
                  <li key={e.id}>
                    <button type="button" onClick={() => setOpen(e)}
                      className="flex w-full flex-wrap items-center gap-x-3 gap-y-1 py-2 text-left text-sm hover:bg-slate-50 dark:hover:bg-slate-900">
                      <span className="whitespace-nowrap tabular-nums text-slate-500">{when(e.at)}</span>
                      <Badge tone={actionTone(e.action)}>{actionLabel(e.action)}</Badge>
                      <span className="text-slate-700 dark:text-slate-200">{e.actorEmail ?? Msg.System}</span>
                      {e.viaSupport && <Badge tone="warning">{Msg.Support}</Badge>}
                      {e.changes.length > 0 && <span className="min-w-0 flex-1 truncate text-slate-500">{changeSummary(e, Msg.More)}</span>}
                    </button>
                  </li>
                ))}
              </ul>
              {entries.length > SHOWN && <p className="mt-2 text-xs text-slate-500">{Msg.ShowingLatest(SHOWN, entries.length)}</p>}
            </>
          )}
      </CardBody>
      <EntryModal entry={open} onOpenChange={(o) => { if (!o) setOpen(null); }} />
    </Card>
  );
}
