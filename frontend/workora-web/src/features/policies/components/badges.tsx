import { Badge } from '@workora/shared/components/ui/badge';
import { ackLabel, ackPercent, policyStatusTone } from '../format';
import { PolicyStatus, type PolicyStatusCode } from '../types';

export function PolicyStatusBadge({ status }: { status: PolicyStatusCode }) {
  return <Badge tone={policyStatusTone(status)}>{PolicyStatus[status]}</Badge>;
}

/** "3 of 4 (75%)" with a bar. */
export function AckProgress({ acknowledged, audience }: { acknowledged: number; audience: number }) {
  const percent = ackPercent(acknowledged, audience);
  return (
    <span className="block min-w-32">
      <span className="block text-sm tabular-nums">{ackLabel(acknowledged, audience)}</span>
      <span className="mt-1 block h-1.5 overflow-hidden rounded-full bg-slate-200 dark:bg-slate-800" role="progressbar" aria-valuenow={percent} aria-valuemin={0} aria-valuemax={100}
        aria-label="Acknowledged">
        <span className="block h-full rounded-full bg-brand-600" style={{ width: `${percent}%` }} />
      </span>
    </span>
  );
}
