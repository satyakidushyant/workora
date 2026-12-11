'use client';

import { CalendarRange, CheckCircle2, Lock, LockOpen, Pencil, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Badge, type BadgeTone } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { FinancialYearModal, type FinancialYearTarget } from '@/features/financial-years/components/financial-year-modal';
import { newestFirst, spanText } from '@/features/financial-years/format';
import { useFinancialYears, useRefreshFinancialYears } from '@/features/financial-years/hooks/useFinancialYears';
import { FinancialYearMessages as Msg, FinancialYearStatusLabels, MonthNames } from '@/features/financial-years/messages';
import { financialYearsService as svc } from '@/features/financial-years/services/financial-years.service';
import type { FinancialYear, FinancialYearStatus } from '@/features/financial-years/types';

const statusTone: Record<FinancialYearStatus, BadgeTone> = { Current: 'success', Open: 'info', Upcoming: 'neutral', Ended: 'warning', Closed: 'neutral' };

type Confirm = { kind: 'close' | 'remove'; year: FinancialYear };

export default function FinancialYearsPage() {
  const [editing, setEditing] = useState<FinancialYearTarget | null>(null);
  const [confirm, setConfirm] = useState<Confirm | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const refresh = useRefreshFinancialYears();
  const { data, error, isLoading, mutate } = useFinancialYears();
  const canManage = data?.canManage ?? false;

  const run = async (y: FinancialYear, action: () => Promise<unknown>, done: string) => {
    setBusy(y.id);
    try {
      await action();
      toast.success(done);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    } finally {
      setBusy(null);
    }
  };

  const onConfirm = async () => {
    const c = confirm!;
    if (c.kind === 'close') await run(c.year, () => svc.close(c.year.id), Msg.Closed(c.year.name));
    else await run(c.year, () => svc.remove(c.year.id), Msg.Removed);
  };

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description}
        actions={canManage && data && <Button onClick={() => setEditing({ suggested: data.suggested })}><Plus className="h-4 w-4" aria-hidden /> {Msg.Add}</Button>} />
      <CompanyNote />

      <div className="grid gap-6 lg:grid-cols-[1fr_18rem]">
        <div>
          {error ? <ErrorState message={error.message || Msg.LoadFailed} onRetry={() => mutate()} />
            : isLoading || !data ? <Card className="space-y-3 p-5">{[0, 1, 2].map((i) => <Skeleton key={i} className="h-12 w-full" />)}</Card>
            : data.items.length === 0 ? <EmptyState icon={<CalendarRange className="h-6 w-6" aria-hidden />} title={Msg.Empty} />
            : (
              <Card className="divide-y divide-slate-100 dark:divide-slate-800">
                {newestFirst(data.items).map((y) => {
                  const a = y.actions;
                  const busyHere = busy === y.id;
                  return (
                    <div key={y.id} className={cn('flex flex-wrap items-center gap-4 px-5 py-4', y.isClosed && 'opacity-70')}>
                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="font-medium text-slate-900 dark:text-slate-100">{y.name}</span>
                          <Badge tone={statusTone[y.status]}>{FinancialYearStatusLabels[y.status]}</Badge>
                          {y.containsToday && !y.isCurrent && <Badge tone="info">{Msg.Today}</Badge>}
                        </div>
                        <p className="text-sm text-slate-500">{spanText(y)} · {Msg.Months(y.months)}</p>
                      </div>
                      {canManage && (
                        <div className="flex shrink-0 flex-wrap items-center gap-1">
                          {a.canMakeCurrent && (
                            <Button variant="ghost" size="sm" disabled={busyHere} onClick={() => run(y, () => svc.makeCurrent(y.id), Msg.MadeCurrent(y.name)).catch(() => undefined)}>
                              <CheckCircle2 className="h-4 w-4" aria-hidden /> {Msg.MakeCurrent}
                            </Button>
                          )}
                          {a.canClose && (
                            <Button variant="ghost" size="sm" disabled={busyHere} onClick={() => setConfirm({ kind: 'close', year: y })}>
                              <Lock className="h-4 w-4" aria-hidden /> {Msg.Close}
                            </Button>
                          )}
                          {a.canReopen && (
                            <Button variant="ghost" size="sm" disabled={busyHere} onClick={() => run(y, () => svc.reopen(y.id), Msg.Reopened(y.name)).catch(() => undefined)}>
                              <LockOpen className="h-4 w-4" aria-hidden /> {Msg.Reopen}
                            </Button>
                          )}
                          {a.canEdit && (
                            <Button variant="ghost" size="icon" aria-label={`${Msg.Edit} ${y.name}`} onClick={() => setEditing({ year: y })}><Pencil className="h-4 w-4" aria-hidden /></Button>
                          )}
                          {a.canDelete && (
                            <Button variant="ghost" size="icon" aria-label={`${Msg.Remove} ${y.name}`} onClick={() => setConfirm({ kind: 'remove', year: y })}><Trash2 className="h-4 w-4" aria-hidden /></Button>
                          )}
                        </div>
                      )}
                    </div>
                  );
                })}
              </Card>
            )}
        </div>

        <aside className="space-y-4">
          <Card className="p-5">
            <h2 className="text-sm font-semibold text-slate-900 dark:text-slate-100">{Msg.Current}</h2>
            {data ? (data.current
              ? <><p className="mt-2 font-medium text-slate-900 dark:text-slate-100">{data.current.name}</p><p className="text-sm text-slate-500">{spanText(data.current)}</p></>
              : <p className="mt-2 text-sm text-slate-500">{Msg.NoCurrent}</p>)
              : <Skeleton className="mt-2 h-4 w-32" />}
          </Card>
          {data && (
            <Card className="p-5">
              <h2 className="text-sm font-semibold text-slate-900 dark:text-slate-100">{Msg.StartsIn}</h2>
              <p className="mt-2 text-sm text-slate-600 dark:text-slate-400">{MonthNames[data.fiscalYearStartMonth - 1] ?? ''}</p>
            </Card>
          )}
        </aside>
      </div>

      <FinancialYearModal target={editing} onOpenChange={(v) => !v && setEditing(null)} />
      <ConfirmModal open={!!confirm} onOpenChange={(v) => !v && setConfirm(null)}
        title={confirm ? (confirm.kind === 'close' ? Msg.CloseTitle(confirm.year.name) : Msg.RemoveTitle(confirm.year.name)) : ''}
        description={confirm?.kind === 'close' ? Msg.CloseText : Msg.RemoveText}
        confirmLabel={confirm?.kind === 'close' ? Msg.Close : Msg.Remove} danger={confirm?.kind === 'remove'} onConfirm={onConfirm} />
    </>
  );
}
