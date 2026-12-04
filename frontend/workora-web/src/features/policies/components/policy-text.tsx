'use client';

import { FileText } from 'lucide-react';
import { useState } from 'react';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { fileSizeLabel } from '@/features/documents/format';
import { policyService as svc } from '../services/policy.service';
import type { PolicyVersion } from '../types';

/** Opens a version's file in a new tab. */
export function PolicyFileLink({ versionId, fileName, fileSizeBytes }: { versionId: number; fileName: string; fileSizeBytes?: number | null }) {
  const [opening, setOpening] = useState(false);
  const open = async () => {
    setOpening(true);
    try {
      await svc.openFile(versionId);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setOpening(false);
    }
  };
  return (
    <button type="button" disabled={opening} onClick={() => void open()}
      className="inline-flex items-center gap-1.5 text-sm font-medium text-brand-600 hover:underline disabled:opacity-60">
      <FileText className="h-4 w-4 shrink-0" aria-hidden />{fileName}
      {fileSizeBytes != null && <span className="font-normal text-slate-500">({fileSizeLabel(fileSizeBytes)})</span>}
    </button>
  );
}

/** A version's text and file. */
export function PolicyText({ version }: { version: PolicyVersion }) {
  return (
    <div className="space-y-4">
      {version.fileName && <PolicyFileLink versionId={version.id} fileName={version.fileName} fileSizeBytes={version.fileSizeBytes} />}
      {version.content
        ? <div className="whitespace-pre-line break-words text-sm leading-6 text-slate-700 dark:text-slate-300">{version.content}</div>
        : !version.fileName && <p className="text-sm text-slate-500">No text yet.</p>}
    </div>
  );
}
