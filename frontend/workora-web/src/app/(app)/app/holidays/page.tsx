'use client';

import { format, parseISO } from 'date-fns';
import { CalendarOff, ChevronLeft, ChevronRight, Pencil, Plus, Trash2, Upload } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { BranchSelect } from '@/features/holidays/components/branch-select';
import { HolidayModal, type HolidayTarget } from '@/features/holidays/components/holiday-modal';
import { ImportModal } from '@/features/holidays/components/import-modal';
import { WeeklyOffModal } from '@/features/holidays/components/weekly-off-modal';
import { WeeklyOffPoliciesCard } from '@/features/holidays/components/weekly-off-policies-card';
import { byMonth, nextHoliday, weeklyOffText } from '@/features/holidays/format';
import { useHolidayCalendar, useRefreshHolidays } from '@/features/holidays/hooks/useHolidays';
import { HolidayMessages as Msg, HolidayTypeLabels } from '@/features/holidays/messages';
import { holidaysService as svc } from '@/features/holidays/services/holidays.service';
import { HolidayType, type Holiday } from '@/features/holidays/types';

const todayIso = () => format(new Date(), 'yyyy-MM-dd');
const typeTone = { [HolidayType.Public]: 'info', [HolidayType.Optional]: 'warning', [HolidayType.Company]: 'neutral' } as const;

export default function HolidaysPage() {
  const [year, setYear] = useState(() => new Date().getFullYear());
  const [branchId, setBranchId] = useState<number | null>(null);
  const [editing, setEditing] = useState<HolidayTarget | null>(null);
  const [removing, setRemoving] = useState<Holiday | null>(null);
  const [importing, setImporting] = useState(false);
  const [weeklyOpen, setWeeklyOpen] = useState(false);
  const refresh = useRefreshHolidays();
  const { data, error, isLoading, mutate } = useHolidayCalendar(year, branchId);
  const canManage = data?.canManage ?? false;
  const today = todayIso();
  const next = data ? nextHoliday(data.holidays, today) : null;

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

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description}
        actions={canManage && <>
          <Button variant="secondary" onClick={() => setImporting(true)}><Upload className="h-4 w-4" aria-hidden /> {Msg.Import}</Button>
          <Button onClick={() => setEditing({ date: `${year}-01-01`, branchId })}><Plus className="h-4 w-4" aria-hidden /> {Msg.Add}</Button>
        </>} />
      <CompanyNote />

      <div className="mb-6 flex flex-wrap items-center gap-3">
        <div className="flex items-center gap-1">
          <Button variant="ghost" size="icon" aria-label={Msg.PreviousYear} onClick={() => setYear((y) => y - 1)}><ChevronLeft className="h-4 w-4" aria-hidden /></Button>
          <span className="min-w-14 text-center text-lg font-semibold tabular-nums text-slate-900 dark:text-slate-100">{year}</span>
          <Button variant="ghost" size="icon" aria-label={Msg.NextYear} onClick={() => setYear((y) => y + 1)}><ChevronRight className="h-4 w-4" aria-hidden /></Button>
        </div>
        {canManage && (
          <div className="w-56"><BranchSelect aria-label={Msg.Branch} value={branchId} onChange={setBranchId} allLabel={Msg.AllBranches} /></div>
        )}
        {data && <span className="text-sm text-slate-500">{Msg.Count(data.holidays.length)}</span>}
      </div>

      <div className="grid gap-6 lg:grid-cols-[1fr_18rem]">
        <div>
          {error ? <ErrorState message={error.message || Msg.LoadFailed} onRetry={() => mutate()} />
            : isLoading || !data ? <Card className="space-y-3 p-5">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-10 w-full" />)}</Card>
            : data.holidays.length === 0 ? <EmptyState icon={<CalendarOff className="h-6 w-6" aria-hidden />} title={Msg.Empty(year)} description={canManage ? Msg.EmptyHint : undefined} />
            : (
              <div className="space-y-6">
                {byMonth(data.holidays).map(([month, list]) => (
                  <section key={month} aria-labelledby={`m-${month}`}>
                    <h2 id={`m-${month}`} className="mb-2 text-sm font-semibold text-slate-500">{month}</h2>
                    <Card className="divide-y divide-slate-100 dark:divide-slate-800">
                      {list.map((h) => {
                        const d = parseISO(h.date);
                        const past = h.date < today;
                        return (
                          <div key={h.id} className={cn('flex items-center gap-4 px-5 py-3', past && 'opacity-60')}>
                            <div className="w-12 shrink-0 text-center">
                              <div className="text-xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{format(d, 'd')}</div>
                              <div className="text-xs text-slate-500">{format(d, 'EEE')}</div>
                            </div>
                            <div className="min-w-0 flex-1">
                              <div className="flex flex-wrap items-center gap-2">
                                <span className="font-medium text-slate-900 dark:text-slate-100">{h.name}</span>
                                <Badge tone={typeTone[h.type]}>{HolidayTypeLabels[h.type]}</Badge>
                                {next?.id === h.id && <Badge tone="success">{Msg.Next}</Badge>}
                              </div>
                              <p className="truncate text-sm text-slate-500">{h.branchName ?? Msg.EveryBranch}{h.description ? ` · ${h.description}` : ''}</p>
                            </div>
                            {canManage && (
                              <div className="flex shrink-0 gap-1">
                                <Button variant="ghost" size="icon" aria-label={`${Msg.Edit} ${h.name}`} onClick={() => setEditing({ holiday: h })}><Pencil className="h-4 w-4" aria-hidden /></Button>
                                <Button variant="ghost" size="icon" aria-label={`${Msg.Remove} ${h.name}`} onClick={() => setRemoving(h)}><Trash2 className="h-4 w-4" aria-hidden /></Button>
                              </div>
                            )}
                          </div>
                        );
                      })}
                    </Card>
                  </section>
                ))}
              </div>
            )}
        </div>

        <aside className="space-y-4">
          <Card className="p-5">
            <div className="flex items-start justify-between gap-2">
              <h2 className="text-sm font-semibold text-slate-900 dark:text-slate-100">{Msg.WeeklyOff}</h2>
              {canManage && data && !data.weeklyOff.policyName && <Button variant="ghost" size="sm" onClick={() => setWeeklyOpen(true)}>{Msg.WeeklyOffEdit}</Button>}
            </div>
            <div className="mt-2 text-sm text-slate-600 dark:text-slate-400">{data ? weeklyOffText(data.weeklyOff) : <Skeleton className="h-4 w-32" />}</div>
            {data && <p className="mt-1 text-xs text-slate-500">{data.weeklyOff.policyName ? Msg.BranchPolicy(data.weeklyOff.policyName) : Msg.CompanyDays}</p>}
          </Card>
          {canManage && <WeeklyOffPoliciesCard canManage={canManage} />}
          {next && (
            <Card className="p-5">
              <h2 className="text-sm font-semibold text-slate-900 dark:text-slate-100">{Msg.Next}</h2>
              <p className="mt-2 font-medium text-slate-900 dark:text-slate-100">{next.name}</p>
              <p className="text-sm text-slate-500">{format(parseISO(next.date), 'EEEE, d MMMM')}</p>
            </Card>
          )}
        </aside>
      </div>

      <HolidayModal target={editing} onOpenChange={(v) => !v && setEditing(null)} />
      <ImportModal open={importing} onOpenChange={setImporting} branchId={branchId} />
      {data && <WeeklyOffModal value={data.weeklyOff} open={weeklyOpen} onOpenChange={setWeeklyOpen} />}
      <ConfirmModal open={!!removing} onOpenChange={(v) => !v && setRemoving(null)} title={removing ? Msg.RemoveTitle(removing.name) : ''}
        description={Msg.RemoveText} confirmLabel={Msg.Remove} danger onConfirm={remove} />
    </>
  );
}
