import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { DocumentMessages } from './messages';
import type { DocumentStatusCode } from './types';

/** Files a document may be (DocumentLimits.FileTypes on the API). */
export const DOCUMENT_EXTENSIONS = ['.pdf', '.jpg', '.jpeg', '.png', '.webp', '.doc', '.docx'] as const;
export const DOCUMENT_ACCEPT = DOCUMENT_EXTENSIONS.join(',');
export const DOCUMENT_MAX_BYTES = 10 * 1024 * 1024;
/** "Expiring soon" on the API: within this many days. */
export const EXPIRING_WITHIN_DAYS = 30;

export function documentStatusTone(status: DocumentStatusCode): BadgeTone {
  return status === 2 ? 'success' : status === 3 ? 'danger' : 'warning';
}

/** "Expired 3 days ago", "Expires today", "Expires in 12 days"; null when it does not expire. */
export function expiryLabel(daysToExpiry: number | null): string | null {
  if (daysToExpiry == null) return null;
  if (daysToExpiry < -1) return `Expired ${-daysToExpiry} days ago`;
  if (daysToExpiry === -1) return 'Expired yesterday';
  if (daysToExpiry === 0) return 'Expires today';
  if (daysToExpiry === 1) return 'Expires tomorrow';
  return `Expires in ${daysToExpiry} days`;
}

/** Red once expired, amber within 30 days, otherwise plain. */
export function expiryLevel(daysToExpiry: number | null): 'expired' | 'soon' | null {
  if (daysToExpiry == null) return null;
  if (daysToExpiry < 0) return 'expired';
  return daysToExpiry <= EXPIRING_WITHIN_DAYS ? 'soon' : null;
}

/** "820 KB", "2.4 MB". */
export function fileSizeLabel(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} KB`;
  const mb = bytes / (1024 * 1024);
  return `${mb < 10 ? mb.toFixed(1) : Math.round(mb)} MB`;
}

/** Why a chosen file cannot be uploaded, or null when it can. */
export function fileProblem(file: Pick<File, 'name' | 'size'> | null | undefined): string | null {
  if (!file) return DocumentMessages.ChooseFile;
  const dot = file.name.lastIndexOf('.');
  const ext = dot < 0 ? '' : file.name.slice(dot).toLowerCase();
  if (!(DOCUMENT_EXTENSIONS as readonly string[]).includes(ext)) return DocumentMessages.FileType;
  if (file.size === 0) return DocumentMessages.FileEmpty;
  if (file.size > DOCUMENT_MAX_BYTES) return DocumentMessages.FileTooLarge;
  return null;
}

/** The expiry filter a link asks for (`?expiry=1` expiring in 30 days, `2` expired), or none. */
export const expiryFromQuery = (value: string | null): '' | '1' | '2' => (value === '1' || value === '2' ? value : '');
