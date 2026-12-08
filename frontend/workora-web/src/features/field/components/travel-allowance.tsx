'use client';

import { Download, Wallet } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { Alert, EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { ExpenseStatusBadge } from '@/features/expenses/components/expense-status';
import { formatMoney } from '@/features/payroll/format';
import { currentMonth } from '@/lib/dates';
import { formatKm, monthBefore, splitMonth } from '../format';
import { useMyTravelAllowance, useRefreshField, useTravelAllowance } from '../hooks/useField';
import { FieldMessages as Msg } from '../messages';
import { fieldService as svc } from '../services/field.service';
import type { TravelAllowanceRow, TravelClaim } from '../types';

/** Last month by default: the first one that can be claimed. */
function useMonth() {
  const latest = currentMonth();
  const [value, setValue] = useState(() => monthBefore(latest));
  return { value, latest, set: setValue, ...splitMonth(value) };
}

function ClaimCell({ claim }: { claim: TravelClaim | null }) {
  return claim ? <ExpenseStatusBadge status={claim.status} /> : <span className="text-sm text-slate-400">{Msg.NotClaimed}</span>;
}

/** A month's travel allowance for the people the caller oversees, with each one's claim and an Excel download. */
export function TravelReport() {
  const m = useMonth();
  const { data, error, isLoading, mutate } = useTravelAllowance(m.year, m.month);
  const [busy, setBusy] = useState(false);
  const download = async () => {
    setBusy(true);
    try {
      await svc.travelExport(m.year, m.month);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };
  const columns: Column<TravelAllowanceRow>[] = [
    { key: 'who', header: Msg.Employee, cell: (r) => <span className="text-sm"><span className="font-medium text-slate-900 dark:text-slate-100">{r.employeeName}</span><span className="block text-xs text-slate-500">{r.employeeCode}</span></span> },
    { key: 'visits', header: Msg.Visits, cell: (r) => <span className="tabular-nums">{r.visits}</span> },
    { key: 'km', header: Msg.Km, cell: (r) => <span className="tabular-nums">{formatKm(r.km)}</span> },
    { key: 'amount', header: Msg.Allowance, cell: (r) => <span className="tabular-nums">{formatMoney(r.amount)}</span> },
    { key: 'claim', header: Msg.Claim, cell: (r) => <ClaimCell claim={r.claim} /> },
  ];
  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label={Msg.Month} htmlFor="ta-month">
          <Input id="ta-month" type="month" className="w-44" max={m.latest} value={m.value} onChange={(e) => e.target.value && m.set(e.target.value)} />
        </Field>
        {data && data.ratePerKm > 0 && <span className="pb-2 text-sm text-slate-500">{Msg.TravelRate(formatMoney(data.ratePerKm))}</span>}
        <span className="ml-auto flex items-center gap-3">
          {data && data.rows.length > 0 && <span className="text-sm text-slate-500">{Msg.TravelTotal(formatKm(data.totalKm), formatMoney(data.totalAmount))}</span>}
          <Button variant="secondary" onClick={download} disabled={busy || !data || data.rows.length === 0}>
            <Download className="h-4 w-4" aria-hidden /> {Msg.DownloadExcel}
          </Button>
        </span>
      </div>
      {data && data.ratePerKm <= 0 && <div className="p-4 pb-0"><Alert tone="info" title={Msg.TravelOff} /></div>}
      <DataTable columns={columns} rows={data?.rows} rowKey={(r) => String(r.employeeId)} loading={isLoading} error={error?.message}
        onRetry={() => mutate()} empty={<EmptyState title={Msg.NoTravel} />} />
    </Card>
  );
}

/** The signed-in employee's travel allowance for a month, and the button that claims it once the month is over. */
export function MyTravelCard() {
  const m = useMonth();
  const { data, error, isLoading, mutate } = useMyTravelAllowance(m.year, m.month);
  const refresh = useRefreshField();
  const [busy, setBusy] = useState(false);
  const claim = async () => {
    setBusy(true);
    try {
      await svc.claimTravel(m.year, m.month);
      toast.success(Msg.TravelClaimed);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      await refresh();
      setBusy(false);
    }
  };
  const rejected = data?.claim?.status === 5 ? data.claim : null;
  return (
    <Card className="space-y-3 p-5">
      <h2 className="flex items-center gap-2 text-sm font-semibold text-slate-900 dark:text-slate-100"><Wallet className="h-4 w-4" aria-hidden /> {Msg.TravelTitle}</h2>
      <Field label={Msg.Month} htmlFor="my-ta-month">
        <Input id="my-ta-month" type="month" className="w-44" max={m.latest} value={m.value} onChange={(e) => e.target.value && m.set(e.target.value)} />
      </Field>
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} />
        : isLoading || !data ? <Skeleton className="h-20 w-full" />
        : data.ratePerKm <= 0 ? <p className="text-sm text-slate-500">{Msg.TravelOff}</p>
        : (
          <>
            <div>
              <p className="text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{formatMoney(data.claim && !rejected ? data.claim.amount : data.amount)}</p>
              <p className="text-sm text-slate-500">
                {Msg.TravelVisits(data.visits)} · {Msg.TravelAmountLine(formatKm(data.claim && !rejected ? data.claim.km : data.km), formatMoney(data.claim && !rejected ? data.claim.ratePerKm : data.ratePerKm))}
              </p>
            </div>
            {data.claim && !rejected && (
              <p className="flex flex-wrap items-center gap-2 text-sm"><ExpenseStatusBadge status={data.claim.status} />
                <Link href="/app/my/expenses" className="text-brand-600 hover:underline">{Msg.SeeExpenses}</Link></p>
            )}
            {rejected && <p className="text-sm text-amber-700 dark:text-amber-400">{Msg.RejectedBecause(rejected.rejectionReason ?? '')}</p>}
            {data.canClaim
              ? <Button onClick={claim} disabled={busy}>{Msg.ClaimAllowance}</Button>
              : !(data.claim && !rejected) && data.whyNot && <p className="text-sm text-slate-500">{data.whyNot}</p>}
            <p className="text-xs text-slate-500">{Msg.TravelHint}</p>
          </>
        )}
    </Card>
  );
}
