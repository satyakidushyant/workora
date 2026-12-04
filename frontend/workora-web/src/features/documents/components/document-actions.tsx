'use client';

import { Check, Pencil, Trash2, Undo2, Upload } from 'lucide-react';
import { useRef, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { DocumentMessages } from '@/features/documents/messages';
import { DOCUMENT_ACCEPT, fileProblem } from '../format';
import { useRefreshDocuments } from '../hooks/useDocuments';
import { documentService as svc } from '../services/document.service';
import type { DocumentRecord } from '../types';
import { DocumentModal } from './document-modal';
import { RejectModal } from './reject-modal';

type Busy = 'verify' | 'replace' | null;

/** The buttons a document offers the caller: verify, send back, new file, edit, delete. */
export function DocumentActions({ document: d }: { document: DocumentRecord }) {
  const refresh = useRefreshDocuments();
  const canManage = useHasPermission(Permissions.DocumentsManage);
  const fileInput = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState<Busy>(null);
  const [dialog, setDialog] = useState<'edit' | 'reject' | 'delete' | null>(null);
  const a = d.actions;

  const run = async (what: Busy, fn: () => Promise<unknown>, message: string) => {
    setBusy(what);
    try {
      await fn();
      toast.success(message);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const replace = (file: File | undefined) => {
    if (fileInput.current) fileInput.current.value = '';
    if (!file) return;
    const problem = fileProblem(file);
    if (problem) { toast.error(problem); return; }
    void run('replace', () => svc.replaceFile(d.id, file), DocumentMessages.FileReplaced);
  };

  if (!(a.verify || a.reject || a.replaceFile || a.edit || a.delete)) return null;
  return (
    <div className="flex flex-wrap items-center gap-2">
      {a.verify && (
        <Button size="sm" loading={busy === 'verify'} onClick={() => void run('verify', () => svc.verify(d.id), DocumentMessages.Verified)}>
          <Check className="h-4 w-4" aria-hidden /> Verify
        </Button>
      )}
      {a.reject && <Button size="sm" variant="secondary" onClick={() => setDialog('reject')}><Undo2 className="h-4 w-4" aria-hidden /> Send back</Button>}
      {a.replaceFile && (
        <>
          <input ref={fileInput} type="file" accept={DOCUMENT_ACCEPT} className="sr-only" aria-label={`New file for ${d.title}`}
            onChange={(e) => replace(e.target.files?.[0])} />
          <Button size="sm" variant={d.status === 3 && d.isMine ? 'primary' : 'secondary'} loading={busy === 'replace'} onClick={() => fileInput.current?.click()}>
            <Upload className="h-4 w-4" aria-hidden /> New file
          </Button>
        </>
      )}
      {a.edit && <Button size="sm" variant="ghost" onClick={() => setDialog('edit')} aria-label={`Edit ${d.title}`}><Pencil className="h-4 w-4" aria-hidden /></Button>}
      {a.delete && <Button size="sm" variant="ghost" onClick={() => setDialog('delete')} aria-label={`Delete ${d.title}`}><Trash2 className="h-4 w-4" aria-hidden /></Button>}

      <DocumentModal document={d} self={d.isMine && !canManage} open={dialog === 'edit'} onOpenChange={(v) => setDialog(v ? 'edit' : null)} />
      <RejectModal document={d} open={dialog === 'reject'} onOpenChange={(v) => setDialog(v ? 'reject' : null)} />
      <ConfirmModal open={dialog === 'delete'} onOpenChange={(v) => setDialog(v ? 'delete' : null)} danger confirmLabel="Delete"
        title={`Delete ${d.title}?`} description="It disappears from every list. The file is kept for the audit trail."
        onConfirm={async () => {
          try {
            await svc.remove(d.id);
            toast.success(DocumentMessages.Deleted);
            await refresh();
          } catch (e) {
            toast.error(ApiError.from(e).message);
            throw e;
          }
        }} />
    </div>
  );
}
