'use client';

import { formatDate } from '@workora/shared/lib/utils';
import { fileSizeLabel } from '../format';
import { DocumentCategory, type DocumentRecord } from '../types';
import { DocumentActions } from './document-actions';
import { DocumentStatusBadge, ExpiryText } from './badges';
import { DocumentFileLink } from './document-file-link';

/** Documents as rows: title (opens the file), what it is, expiry, status and the caller's actions. */
export function DocumentList({ documents, showStatus = true }: { documents: DocumentRecord[]; showStatus?: boolean }) {
  return (
    <ul className="divide-y divide-slate-200 rounded-lg border border-slate-200 dark:divide-slate-800 dark:border-slate-800">
      {documents.map((d) => (
        <li key={d.id} className="flex flex-col gap-3 p-3 sm:flex-row sm:items-start sm:justify-between">
          <div className="min-w-0 text-sm">
            <DocumentFileLink document={d} />
            <p className="mt-1 flex flex-wrap gap-x-3 gap-y-1 text-xs text-slate-500">
              <span>{DocumentCategory[d.category]}</span>
              {d.expiryDate && <span>Valid till {formatDate(d.expiryDate)}</span>}
              <ExpiryText daysToExpiry={d.daysToExpiry} />
              <span>{d.fileName} · {fileSizeLabel(d.fileSizeBytes)}</span>
              <span>Uploaded {d.uploadedByName ? `by ${d.uploadedByName} ` : ''}on {formatDate(d.uploadedAt)}</span>
            </p>
            {d.status === 3 && d.rejectReason && (
              <p className="mt-1 text-xs text-red-700 dark:text-red-400">Sent back{d.reviewedByName ? ` by ${d.reviewedByName}` : ''}: {d.rejectReason}</p>
            )}
          </div>
          <div className="flex shrink-0 flex-wrap items-center gap-2">
            {showStatus && <DocumentStatusBadge status={d.status} />}
            <DocumentActions document={d} />
          </div>
        </li>
      ))}
    </ul>
  );
}
