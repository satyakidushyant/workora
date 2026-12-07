'use client';

import { Ban, CirclePlay, ListPlus, Pencil, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { PayheadModal } from '@/features/payheads/components/payhead-modal';
import { split, valueText } from '@/features/payheads/format';
import { wageText } from '@/features/payroll/format';
import { usePayheads } from '@/features/payheads/hooks/usePayheads';
import { PayheadMessages as Msg } from '@/features/payheads/messages';
import { payheadsService as svc } from '@/features/payheads/services/payheads.service';
import { PayheadCategory, type Payhead } from '@/features/payheads/types';
import { PayrollTabs } from '@/features/payroll/components/payroll-tabs';
import { useRefreshPayroll } from '@/features/payroll/hooks/usePayroll';

function PayheadsPage() {
  const { data, error, isLoading, mutate } = usePayheads();
  const refresh = useRefreshPayroll();
  const [editing, setEditing] = useState<Payhead | 'new' | null>(null);
  const [removing, setRemoving] = useState<Payhead | null>(null);
  const [busy, setBusy] = useState(false);
  const canManage = data?.canManage ?? false;

  const act = async (action: () => Promise<string | null | undefined | void>, done: string) => {
    setBusy(true);
    try {
      const message = await action();
      toast.success(message || done);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  const addUsual = () => act(async () => (await svc.addDefaults()).message, Msg.Saved);

  const remove = async () => {
    try {
      await svc.remove(removing!.id);
      toast.success(Msg.Removed);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  const section = (title: string, list: Payhead[]) => (
    <Card>
      <CardHeader title={title} />
      {list.length === 0 ? <p className="px-5 pb-5 text-sm text-slate-500">—</p> : (
        <div className="divide-y divide-slate-100 dark:divide-slate-800">
          {list.map((p) => (
            <div key={p.id} className={cn('flex flex-wrap items-center gap-3 px-5 py-3', !p.isActive && 'opacity-60')}>
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="font-medium text-slate-900 dark:text-slate-100">{p.name}</span>
                  <code className="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-slate-600 dark:bg-slate-800 dark:text-slate-300">{p.code}</code>
                  <Badge tone={p.category === 4 ? 'warning' : 'neutral'}>{PayheadCategory[p.category]}</Badge>
                  {!p.isActive && <Badge tone="neutral">{Msg.Stopped}</Badge>}
                </div>
                <p className="text-sm text-slate-500">
                  {valueText(p)} · {p.isTaxable ? Msg.Taxable : Msg.NotTaxable}{wageText(p) && <> · {wageText(p)}</>} · {Msg.UsedIn(p.usedIn)}
                  {p.isStatutory && <> · {Msg.Statutory}</>}
                </p>
              </div>
              {canManage && (
                <div className="flex shrink-0 items-center gap-1">
                  <Button variant="ghost" size="sm" disabled={busy}
                    onClick={() => act(async () => { await svc.setActive(p.id, !p.isActive); }, p.isActive ? Msg.StoppedOk(p.name) : Msg.StartedOk(p.name))}>
                    {p.isActive ? <><Ban className="h-4 w-4" aria-hidden /> {Msg.StopUsing}</> : <><CirclePlay className="h-4 w-4" aria-hidden /> {Msg.UseAgain}</>}
                  </Button>
                  <Button variant="ghost" size="icon" aria-label={`${Msg.Edit} ${p.name}`} onClick={() => setEditing(p)}><Pencil className="h-4 w-4" aria-hidden /></Button>
                  {p.canDelete && <Button variant="ghost" size="icon" aria-label={`${Msg.Remove} ${p.name}`} onClick={() => setRemoving(p)}><Trash2 className="h-4 w-4" aria-hidden /></Button>}
                </div>
              )}
            </div>
          ))}
        </div>
      )}
    </Card>
  );

  const groups = data ? split(data.items) : null;
  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description}
        actions={canManage && data && <>
          {data.missingDefaults > 0 && <Button variant="secondary" disabled={busy} onClick={addUsual}><ListPlus className="h-4 w-4" aria-hidden /> {Msg.AddUsual(data.missingDefaults)}</Button>}
          <Button onClick={() => setEditing('new')}><Plus className="h-4 w-4" aria-hidden /> {Msg.Add}</Button>
        </>} />
      <PayrollTabs />
      <CompanyNote />
      {error ? <ErrorState message={error.message || Msg.LoadFailed} onRetry={() => mutate()} />
        : isLoading || !data || !groups ? <Skeleton className="h-40" />
        : data.items.length === 0 ? <Card><EmptyState title={Msg.Empty} description={canManage ? Msg.EmptyHint : undefined} /></Card>
        : (
          <div className="grid gap-6 lg:grid-cols-2">
            {section(Msg.Earnings, groups.earnings)}
            {section(Msg.Deductions, groups.deductions)}
          </div>
        )}
      <PayheadModal target={editing} onOpenChange={(v) => !v && setEditing(null)} />
      <ConfirmModal open={!!removing} onOpenChange={(v) => !v && setRemoving(null)} title={removing ? Msg.RemoveTitle(removing.name) : ''}
        description={Msg.RemoveText} confirmLabel={Msg.Remove} danger onConfirm={remove} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PayrollManage}><PayheadsPage /></RequirePermission>;
}
