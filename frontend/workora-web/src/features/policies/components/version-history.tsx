'use client';

import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Modal } from '@workora/shared/components/ui/modal';
import { formatDate } from '@workora/shared/lib/utils';
import { usePolicyVersion } from '../hooks/usePolicies';
import type { PolicyDetail } from '../types';
import { PolicyText } from './policy-text';

/** Published versions, latest first; any can be read. */
export function VersionHistory({ policy: p }: { policy: PolicyDetail }) {
  const [open, setOpen] = useState<number | null>(null);
  const { data, error, mutate } = usePolicyVersion(p.id, open);
  const chosen = p.history.find((h) => h.id === open);

  return (
    <>
      <ol className="space-y-3">
        {p.history.map((h) => (
          <li key={h.id} className="text-sm">
            <span className="flex items-center justify-between gap-2">
              <span className="font-medium text-slate-900 dark:text-slate-100">Version {h.number}{h.number === p.current?.number && <span className="ml-1.5 text-xs font-normal text-slate-500">(in force)</span>}</span>
              <Button size="sm" variant="ghost" onClick={() => setOpen(h.id)}>Read</Button>
            </span>
            <span className="block text-xs text-slate-500">
              Effective {formatDate(h.effectiveDate)}{h.publishedAt ? ` · published ${formatDate(h.publishedAt)}` : ''}{h.publishedByName ? ` by ${h.publishedByName}` : ''}
            </span>
            {h.changeNote && <span className="mt-0.5 block text-xs text-slate-600 dark:text-slate-400">{h.changeNote}</span>}
          </li>
        ))}
      </ol>
      <Modal open={open != null} onOpenChange={(v) => !v && setOpen(null)} wide title={`${p.title}, version ${chosen?.number ?? ''}`}
        description={chosen ? `Effective ${formatDate(chosen.effectiveDate)}` : undefined}
        footer={<Button variant="secondary" onClick={() => setOpen(null)}>Close</Button>}>
        {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : !data ? <Skeleton className="h-40" /> : <PolicyText version={data} />}
      </Modal>
    </>
  );
}
