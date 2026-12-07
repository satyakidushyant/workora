'use client';

import { Pencil, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { policyBranchesText, weeklyOffText } from '../format';
import { useRefreshHolidays, useWeeklyOffPolicies } from '../hooks/useHolidays';
import { HolidayMessages as Msg } from '../messages';
import { holidaysService as svc } from '../services/holidays.service';
import type { WeeklyOffPolicy } from '../types';
import { WeeklyOffPolicyModal } from './weekly-off-policy-modal';

/** The weekly-off policies and their branches; HR adds, changes and removes them. */
export function WeeklyOffPoliciesCard({ canManage }: { canManage: boolean }) {
  const { data, isLoading } = useWeeklyOffPolicies();
  const refresh = useRefreshHolidays();
  const [editing, setEditing] = useState<WeeklyOffPolicy | 'new' | null>(null);
  const [removing, setRemoving] = useState<WeeklyOffPolicy | null>(null);

  const remove = async () => {
    try {
      await svc.removePolicy(removing!.id);
      toast.success(Msg.PolicyRemoved);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  return (
    <Card className="p-5">
      <div className="flex items-start justify-between gap-2">
        <h2 className="text-sm font-semibold text-slate-900 dark:text-slate-100">{Msg.Policies}</h2>
        {canManage && <Button variant="ghost" size="sm" onClick={() => setEditing('new')}><Plus className="h-4 w-4" aria-hidden /> {Msg.AddPolicy}</Button>}
      </div>
      <p className="mt-1 text-xs text-slate-500">{Msg.PoliciesHelp}</p>
      {isLoading || !data ? <Skeleton className="mt-3 h-10 w-full" /> : data.policies.length === 0 ? (
        <p className="mt-3 text-sm text-slate-600 dark:text-slate-400">{Msg.PoliciesEmpty}</p>
      ) : (
        <ul className="mt-3 divide-y divide-slate-100 dark:divide-slate-800">
          {data.policies.map((p) => (
            <li key={p.id} className="flex items-start gap-2 py-2">
              <div className="min-w-0 flex-1">
                <p className="text-sm font-medium text-slate-900 dark:text-slate-100">{p.name}</p>
                <p className="text-sm text-slate-600 dark:text-slate-400">{weeklyOffText(p)}</p>
                <p className="text-xs text-slate-500">{policyBranchesText(p.branches)}</p>
              </div>
              {canManage && (
                <div className="flex shrink-0">
                  <Button variant="ghost" size="icon" aria-label={`${Msg.Edit} ${p.name}`} onClick={() => setEditing(p)}><Pencil className="h-4 w-4" aria-hidden /></Button>
                  <Button variant="ghost" size="icon" aria-label={`${Msg.Remove} ${p.name}`} onClick={() => setRemoving(p)}><Trash2 className="h-4 w-4" aria-hidden /></Button>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}
      <WeeklyOffPolicyModal target={editing} onOpenChange={(v) => !v && setEditing(null)} />
      <ConfirmModal open={!!removing} onOpenChange={(v) => !v && setRemoving(null)} title={removing ? Msg.RemovePolicyTitle(removing.name) : ''}
        description={Msg.RemovePolicyText} confirmLabel={Msg.Remove} danger onConfirm={remove} />
    </Card>
  );
}
