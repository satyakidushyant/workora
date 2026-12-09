import { Badge } from '../ui/badge';
import type { Column } from '../ui/data-table';
import { formatDate } from '../../lib/utils';

export interface SupportAccessLog {
  action: string;
  actorEmail: string | null;
  details: string | null;
  ipAddress: string | null;
  timestamp: string;
  uuid: string;
}

/** Support log details are JSON ({ Method, Path, Reason, WriteAllowed }); older rows may be plain text. */
function parseDetails(details: string | null): { request?: string; reason?: string; write?: boolean; text?: string } {
  if (!details) return {};
  try {
    const d = JSON.parse(details) as { Method?: string; Path?: string; Reason?: string; WriteAllowed?: boolean };
    return { request: [d.Method, d.Path].filter(Boolean).join(' ') || undefined, reason: d.Reason, write: d.WriteAllowed };
  } catch {
    return { text: details };
  }
}

export const supportLogColumns: Column<SupportAccessLog>[] = [
  { key: 'when', header: 'When', cell: (l) => formatDate(l.timestamp, 'dd MMM yyyy, HH:mm') },
  { key: 'who', header: 'Platform user', cell: (l) => l.actorEmail ?? '—' },
  { key: 'reason', header: 'Reason', cell: (l) => { const d = parseDetails(l.details); return d.reason ?? d.text ?? '—'; } },
  {
    key: 'request',
    header: 'Request',
    cell: (l) => {
      const d = parseDetails(l.details);
      return (
        <span className="flex items-center gap-2">
          <code className="text-xs">{d.request ?? l.action}</code>
          {d.write && <Badge tone="warning">Write access</Badge>}
        </span>
      );
    },
  },
];
