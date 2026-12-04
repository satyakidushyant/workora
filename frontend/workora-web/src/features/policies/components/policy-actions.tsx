'use client';

import { Archive, FilePlus2, Pencil, RotateCcw, Trash2 } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { PolicyMessages } from '@/features/policies/messages';
import { useRefreshPolicies } from '../hooks/usePolicies';
import { policyService as svc } from '../services/policy.service';
import type { PolicyDetail } from '../types';
import { PolicyModal } from './policy-modal';

type Dialog = 'edit' | 'version' | 'archive' | 'restore' | 'delete' | null;

/** HR's buttons for a policy, as the server allows. Publishing and discarding sit on the draft. */
export function PolicyActionButtons({ policy: p }: { policy: PolicyDetail }) {
  const router = useRouter();
  const refresh = useRefreshPolicies();
  const [dialog, setDialog] = useState<Dialog>(null);
  const a = p.actions;
  const close = (v: boolean) => !v && setDialog(null);
  if (!a.edit && !a.newVersion && !a.archive && !a.restore && !a.delete) return null;

  const run = (fn: () => Promise<unknown>, message: string, after?: () => void) => async () => {
    try {
      await fn();
      toast.success(message);
      if (after) after();
      else await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  return (
    <div className="flex flex-wrap gap-2">
      {a.newVersion && <Button onClick={() => setDialog('version')}><FilePlus2 className="h-4 w-4" aria-hidden /> New version</Button>}
      {a.restore && <Button onClick={() => setDialog('restore')}><RotateCcw className="h-4 w-4" aria-hidden /> Publish again</Button>}
      {a.edit && <Button variant="secondary" onClick={() => setDialog('edit')}><Pencil className="h-4 w-4" aria-hidden /> Edit details</Button>}
      {a.archive && <Button variant="ghost" onClick={() => setDialog('archive')}><Archive className="h-4 w-4" aria-hidden /> Archive</Button>}
      {a.delete && <Button variant="ghost" onClick={() => setDialog('delete')}><Trash2 className="h-4 w-4" aria-hidden /> Delete</Button>}

      <PolicyModal policy={p} open={dialog === 'edit'} onOpenChange={close} />
      <ConfirmModal open={dialog === 'version'} onOpenChange={close} title={`Start version ${(p.current?.number ?? 0) + 1}?`}
        description="It starts as a copy of the current version. Employees keep seeing the current one until you publish the new one."
        confirmLabel="Start draft" onConfirm={run(() => svc.startVersion(p.id), PolicyMessages.NewVersion)} />
      <ConfirmModal open={dialog === 'archive'} onOpenChange={close} title={`Archive ${p.title}?`}
        description="Employees no longer see it. Acknowledgments are kept, and you can publish it again later."
        confirmLabel="Archive" onConfirm={run(() => svc.archive(p.id), PolicyMessages.Archived)} />
      <ConfirmModal open={dialog === 'restore'} onOpenChange={close} title={`Publish ${p.title} again?`}
        description={`Employees see version ${p.current?.number ?? ''} again.`}
        confirmLabel="Publish again" onConfirm={run(() => svc.restore(p.id), PolicyMessages.Restored)} />
      <ConfirmModal open={dialog === 'delete'} onOpenChange={close} danger title={`Delete ${p.title}?`}
        description="It was never published, so nobody has seen it." confirmLabel="Delete"
        onConfirm={run(() => svc.remove(p.id), PolicyMessages.Deleted, () => { void refresh(); router.push('/app/policies'); })} />
    </div>
  );
}
