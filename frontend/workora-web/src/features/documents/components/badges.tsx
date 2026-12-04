import { Badge } from '@workora/shared/components/ui/badge';
import { cn } from '@workora/shared/lib/utils';
import { documentStatusTone, expiryLabel, expiryLevel } from '../format';
import { DocumentStatus, type DocumentStatusCode } from '../types';

export function DocumentStatusBadge({ status }: { status: DocumentStatusCode }) {
  return <Badge tone={documentStatusTone(status)}>{DocumentStatus[status]}</Badge>;
}

/** "Expires in 12 days" in amber within 30 days, red once expired; nothing when it does not expire. */
export function ExpiryText({ daysToExpiry, className }: { daysToExpiry: number | null; className?: string }) {
  const label = expiryLabel(daysToExpiry);
  if (!label) return null;
  const level = expiryLevel(daysToExpiry);
  return (
    <span className={cn(level === 'expired' ? 'font-medium text-red-600 dark:text-red-400' : level === 'soon' ? 'text-amber-700 dark:text-amber-400' : 'text-slate-500', className)}>
      {label}
    </span>
  );
}
