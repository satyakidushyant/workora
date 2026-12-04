'use client';

import { CheckCircle2 } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody } from '@workora/shared/components/ui/card';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { PolicyMessages } from '@/features/policies/messages';
import { useRefreshPolicies } from '../hooks/usePolicies';
import { policyService as svc } from '../services/policy.service';
import type { PolicyDetail } from '../types';

/** The signed-in employee's acknowledgment of the version in force. */
export function AcknowledgeCard({ policy: p }: { policy: PolicyDetail }) {
  const refresh = useRefreshPolicies();
  const [busy, setBusy] = useState(false);
  const current = p.current;
  if (!current || !p.requiresAcknowledgment || p.status !== 2) return null;
  const done = p.myAcknowledgedVersion === current.number;
  if (!done && !p.actions.acknowledge) return null;

  const acknowledge = async () => {
    setBusy(true);
    try {
      await svc.acknowledge(p.id, current.number);
      toast.success(PolicyMessages.Acknowledged);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card>
      <CardBody>
        {done ? (
          <p className="flex items-center gap-2 text-sm text-emerald-700 dark:text-emerald-400">
            <CheckCircle2 className="h-5 w-5 shrink-0" aria-hidden />
            You acknowledged version {current.number} on {formatDate(p.myAcknowledgedAt!)}.
          </p>
        ) : (
          <div className="space-y-3">
            <p className="text-sm font-medium text-slate-900 dark:text-slate-100">Please read the policy and confirm.</p>
            {p.myAcknowledgedVersion != null && (
              <p className="text-sm text-slate-500">
                You acknowledged version {p.myAcknowledgedVersion}. Version {current.number} changed it{current.changeNote ? `: ${current.changeNote}` : '.'}
              </p>
            )}
            <Button loading={busy} onClick={() => void acknowledge()}>I have read and understood version {current.number}</Button>
          </div>
        )}
      </CardBody>
    </Card>
  );
}
