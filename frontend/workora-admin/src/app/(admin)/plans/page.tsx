'use client';

import { Plus } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { moduleLabel } from '@workora/shared/constants/modules';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatNumber } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { PlanModal } from '@/features/platform/components/plan-modal';
import { usePlans } from '@/features/platform/hooks/usePlatform';
import { PlanMessages as M } from '@/features/platform/messages';
import { platformService as svc } from '@/features/platform/services/platform.service';
import { BillingCycle, type Plan } from '@/features/platform/types';

type PlanAction = 'deactivate' | 'activate' | 'delete';

export default function PlansPage() {
  const { data, error, isLoading, mutate } = usePlans();
  const [editing, setEditing] = useState<{ plan: Plan | null } | null>(null);
  const [pending, setPending] = useState<{ plan: Plan; action: PlanAction } | null>(null);
  const refresh = () => { void mutate(); };

  const run = async () => {
    if (!pending) return;
    const { plan, action } = pending;
    try {
      const { message } = action === 'delete'
        ? await svc.deletePlan(plan.id)
        : await svc.updatePlan(plan.id, {
          name: plan.name, description: plan.description ?? '', price: plan.price, billingCycle: plan.billingCycle,
          maxEmployees: plan.maxEmployees ?? 1, maxCompanies: plan.maxCompanies ?? 1, trialDays: plan.trialDays, isPublic: plan.isPublic,
          modules: null, isActive: action === 'activate',
        });
      toast.success(message || M.Done);
      refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  const columns: Column<Plan>[] = [
    { key: 'name', header: M.Plan, cell: (p) => (
      <div>
        <p className="font-medium text-slate-900 dark:text-slate-100">{p.name}</p>
        <p className="text-xs text-slate-500">{p.code}{p.description ? ` · ${p.description}` : ''}</p>
      </div>
    ) },
    { key: 'price', header: M.Price, cell: (p) => <span className="whitespace-nowrap">{`${formatNumber(p.price)} / ${BillingCycle[p.billingCycle] ?? p.billingCycle}`}</span> },
    { key: 'seats', header: M.Employees, cell: (p) => (p.maxEmployees ? formatNumber(p.maxEmployees) : '—') },
    { key: 'companies', header: M.Companies, cell: (p) => (p.maxCompanies ? formatNumber(p.maxCompanies) : '—') },
    { key: 'modules', header: M.Modules, cell: (p) => <span title={p.modules.map(moduleLabel).join(', ')}>{p.modules.length}</span> },
    { key: 'trial', header: M.Trial, cell: (p) => (p.trialDays ? M.Days(p.trialDays) : M.NoTrial) },
    { key: 'status', header: M.Status, cell: (p) => (
      <div className="flex gap-1">
        <Badge tone={p.isActive ? 'success' : 'neutral'}>{p.isActive ? M.Active : M.Inactive}</Badge>
        {!p.isPublic && <Badge>{M.Private}</Badge>}
      </div>
    ) },
    { key: 'actions', header: M.Actions, className: 'text-right', cell: (p) => (
      <div className="flex justify-end gap-1">
        <Button size="sm" variant="secondary" onClick={() => setEditing({ plan: p })}>{M.Edit}</Button>
        {p.isActive
          ? <Button size="sm" variant="ghost" onClick={() => setPending({ plan: p, action: 'deactivate' })}>{M.Deactivate}</Button>
          : <Button size="sm" variant="secondary" onClick={() => setPending({ plan: p, action: 'activate' })}>{M.Activate}</Button>}
        <Button size="sm" variant="ghost" onClick={() => setPending({ plan: p, action: 'delete' })}>{M.Delete}</Button>
      </div>
    ) },
  ];

  const confirm = pending && {
    deactivate: { title: M.DeactivateTitle(pending.plan.name), text: M.DeactivateText, label: M.Deactivate, danger: true },
    activate: { title: M.ActivateTitle(pending.plan.name), text: M.ActivateText, label: M.Activate, danger: false },
    delete: { title: M.DeleteTitle(pending.plan.name), text: M.DeleteText, label: M.Delete, danger: true },
  }[pending.action];

  return (
    <>
      <PageHeader title={M.Title} description={M.Description}
        actions={<Button onClick={() => setEditing({ plan: null })}><Plus className="h-4 w-4" aria-hidden /> {M.NewPlan}</Button>} />
      <Card>
        <DataTable columns={columns} rows={data} rowKey={(p) => String(p.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      </Card>
      <PlanModal open={!!editing} plan={editing?.plan ?? null} onClose={() => setEditing(null)} onDone={refresh} />
      {confirm && (
        <ConfirmModal open onOpenChange={(v) => { if (!v) setPending(null); }} title={confirm.title} description={confirm.text}
          confirmLabel={confirm.label} danger={confirm.danger} onConfirm={run} />
      )}
    </>
  );
}
