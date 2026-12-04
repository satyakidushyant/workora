'use client';

import { FileText } from 'lucide-react';
import { useState } from 'react';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { documentService as svc } from '../services/document.service';
import type { DocumentRecord } from '../types';

/** The document's title; opens the file in a new tab. */
export function DocumentFileLink({ document: d, className }: { document: DocumentRecord; className?: string }) {
  const [opening, setOpening] = useState(false);
  const open = async () => {
    setOpening(true);
    try {
      await svc.open(d.id);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setOpening(false);
    }
  };
  return (
    <button type="button" disabled={opening} onClick={() => void open()} title={`Open ${d.fileName}`}
      className={cn('inline-flex items-center gap-1.5 text-left font-medium text-brand-600 hover:underline disabled:opacity-60', className)}>
      <FileText className="h-4 w-4 shrink-0" aria-hidden />{d.title}
    </button>
  );
}
