import { Badge } from '@workora/shared/components/ui/badge';
import { formatDate } from '@workora/shared/lib/utils';
import { leaveTone } from '../format';
import { LeaveStatus, type LeaveRequest, type LeaveStatusCode } from '../types';

export function LeaveStatusBadge({ status }: { status: LeaveStatusCode }) {
  return <Badge tone={leaveTone(status)}>{LeaveStatus[status]}</Badge>;
}

/** Status plus the latest approver note, for table cells. */
export function LeaveStatusCell({ request }: { request: LeaveRequest }) {
  const last = request.approvals.at(-1);
  return (
    <div>
      <LeaveStatusBadge status={request.status} />
      {last?.comments && <p className="mt-1 max-w-48 truncate text-xs text-slate-500" title={last.comments}>{last.comments}</p>}
    </div>
  );
}

/** Who did what, oldest first. */
export function ApprovalTrail({ request }: { request: LeaveRequest }) {
  if (!request.approvals.length) return null;
  return (
    <ol className="space-y-1 text-xs text-slate-600 dark:text-slate-400">
      {request.approvals.map((a) => (
        <li key={a.id}>
          {a.approverRole} {a.status.toLowerCase()} on {formatDate(a.actionDate, 'dd MMM yyyy')}
          {a.comments ? <> — “{a.comments}”</> : null}
        </li>
      ))}
    </ol>
  );
}
