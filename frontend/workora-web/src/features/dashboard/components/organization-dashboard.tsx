'use client';

import Link from 'next/link';
import { BriefcaseBusiness, CalendarDays, ChevronRight, ClipboardCheck, Clock, HandCoins, Hourglass, ReceiptText, Users, type LucideIcon } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, CardArrow, DarkCard } from '@workora/shared/components/ui/card';
import { cn, formatNumber } from '@workora/shared/lib/utils';
import { PayrollStatusBadge } from '@/features/payroll/components/payroll-status';
import { periodLabel } from '@/features/payroll/format';
import { ofLimit, percent, usageTone, usedShare } from '../format';
import { attendanceStrip } from '../strip';
import type { CompanyKpis, OrganizationSummary } from '../services/dashboard.service';

const PENDING: { key: keyof Omit<CompanyKpis['pending'], 'total'>; label: string; href: string; icon: LucideIcon }[] = [
  { key: 'leave', label: 'Leave requests', href: '/app/leave', icon: CalendarDays },
  { key: 'expenses', label: 'Expense claims', href: '/app/expenses', icon: ReceiptText },
  { key: 'loans', label: 'Loan requests', href: '/app/loans', icon: HandCoins },
  { key: 'overtime', label: 'Overtime requests', href: '/app/overtime', icon: Hourglass },
  { key: 'corrections', label: 'Attendance corrections', href: '/app/attendance/corrections', icon: Clock },
  { key: 'declarations', label: 'Tax declarations', href: '/app/compliance/declarations', icon: ClipboardCheck },
];

/** The big figures beside the greeting: headcount, requests waiting and open vacancies. */
export function HeadlineFigures({ k }: { k: CompanyKpis }) {
  const figures: { label: string; value: number; icon: LucideIcon }[] = [
    { label: 'Employees', value: k.headcount, icon: Users },
    { label: 'Waiting', value: k.pending.total, icon: ClipboardCheck },
    { label: 'Open vacancies', value: k.openings, icon: BriefcaseBusiness },
  ];
  return (
    <dl className="flex flex-wrap items-end gap-x-10 gap-y-4">
      {figures.map((f) => {
        const Icon = f.icon;
        return (
          <div key={f.label} className="flex items-end gap-2.5">
            <span className="mb-2 flex h-7 w-7 items-center justify-center rounded-full bg-white/80 ring-1 ring-black/5 dark:bg-white/10 dark:ring-white/10"><Icon className="h-3.5 w-3.5 text-slate-600 dark:text-slate-300" aria-hidden /></span>
            <div>
              <dd className="text-5xl font-extralight leading-none tracking-tight tabular-nums text-slate-900 sm:text-6xl dark:text-slate-50">{formatNumber(f.value)}</dd>
              <dt className="mt-1 text-sm text-slate-600 dark:text-slate-400">{f.label}</dt>
            </div>
          </div>
        );
      })}
    </dl>
  );
}

const STRIP_STYLE = {
  present: 'bg-ink text-white dark:bg-slate-100 dark:text-slate-900',
  leave: 'bg-brand-300 text-slate-900',
  notIn: 'bg-hatch text-slate-700 ring-1 ring-inset ring-slate-900/10 dark:text-slate-300 dark:ring-white/10',
} as const;

/** Today's attendance as one pill strip: in, on leave and not in yet, each sized by its share of the headcount. */
export function AttendanceStrip({ k }: { k: CompanyKpis }) {
  const parts = attendanceStrip(k.headcount, k.presentToday, k.onLeaveToday);
  if (parts.length === 0) return <p className="text-sm text-slate-500">No active employees yet.</p>;
  return (
    <div role="img" aria-label={parts.map((p) => `${p.label}: ${p.count} (${p.share}%)`).join(', ')} className="flex w-full max-w-3xl gap-1">
      {parts.map((p) => (
        <div key={p.key} style={{ flexGrow: Math.max(p.share, 9), flexBasis: 0 }} className="min-w-0" title={`${p.label}: ${formatNumber(p.count)} of ${formatNumber(k.headcount)}`}>
          <p className="mb-2 truncate px-1 text-sm text-slate-600 dark:text-slate-400">{p.label}</p>
          <div className={cn('flex h-12 items-center rounded-full px-4 text-sm tabular-nums', STRIP_STYLE[p.key])}>
            {p.share}%<span className="ml-1.5 hidden opacity-70 sm:inline">· {formatNumber(p.count)}</span>
          </div>
        </div>
      ))}
    </div>
  );
}

/** Attendance rate today as a ring, like a dial. */
export function AttendanceRingCard({ k }: { k: CompanyKpis }) {
  const rate = k.attendanceRate;
  const r = 70;
  const c = 2 * Math.PI * r;
  const shown = rate === null ? 0 : Math.min(100, Math.max(0, rate));
  const expected = Math.max(0, k.headcount - k.onLeaveToday);
  return (
    <Card className="flex flex-col p-6">
      <div className="flex items-start justify-between">
        <h2 className="text-xl font-normal tracking-tight text-slate-900 dark:text-slate-100">Attendance today</h2>
        <CardArrow href="/app/attendance" label="Open attendance" />
      </div>
      <div className="relative mx-auto my-4 h-44 w-44">
        <svg viewBox="0 0 180 180" className="h-full w-full -rotate-90" aria-hidden>
          <circle cx="90" cy="90" r={r + 12} fill="none" stroke="currentColor" strokeWidth="6" strokeDasharray="1.5 6" className="text-slate-400/70" />
          <circle cx="90" cy="90" r={r} fill="none" stroke="currentColor" strokeWidth="14" className="text-slate-900/[0.06] dark:text-white/10" />
          <circle cx="90" cy="90" r={r} fill="none" stroke="currentColor" strokeWidth="14" strokeLinecap="round" className="text-brand-300"
            strokeDasharray={`${(shown / 100) * c} ${c}`} />
        </svg>
        <div className="absolute inset-0 flex flex-col items-center justify-center">
          <span className="text-4xl font-light tabular-nums text-slate-900 dark:text-slate-50">{percent(rate)}</span>
          <span className="text-xs text-slate-500">in of expected</span>
        </div>
      </div>
      <p className="mt-auto text-center text-sm text-slate-600 dark:text-slate-400">
        {formatNumber(k.presentToday)} of {formatNumber(expected)} in · {formatNumber(k.onLeaveToday)} on leave
      </p>
    </Card>
  );
}

/** The latest payroll run of the company. */
export function PayrollCard({ k }: { k: CompanyKpis }) {
  return (
    <Card className="flex flex-col p-6">
      <div className="flex items-start justify-between">
        <h2 className="text-xl font-normal tracking-tight text-slate-900 dark:text-slate-100">Payroll</h2>
        <CardArrow href="/app/payroll" label="Open payroll" />
      </div>
      {k.payroll ? (
        <>
          <p className="mt-6 text-5xl font-extralight tracking-tight text-slate-900 dark:text-slate-50">{periodLabel(k.payroll.month, k.payroll.year)}</p>
          <p className="mt-1 text-sm text-slate-500">Latest run</p>
          <div className="mt-auto pt-6"><PayrollStatusBadge status={k.payroll.status} /></div>
        </>
      ) : (
        <p className="mt-6 text-sm text-slate-500">No payroll run yet.</p>
      )}
      <div className="mt-6 flex items-end justify-between border-t border-dashed border-slate-900/10 pt-4 dark:border-white/10">
        <div>
          <p className="text-3xl font-light tabular-nums text-slate-900 dark:text-slate-50">{formatNumber(k.openJobs)}</p>
          <p className="text-xs text-slate-500">Job posting{k.openJobs === 1 ? '' : 's'} open</p>
        </div>
        <Link href="/app/recruitment" className="text-sm text-slate-600 underline-offset-4 hover:underline dark:text-slate-300">Recruitment</Link>
      </div>
    </Card>
  );
}

function Meter({ label, used, limit }: { label: string; used: number; limit: number | null }) {
  const share = usedShare(used, limit);
  const tone = usageTone(share);
  return (
    <div>
      <div className="flex items-baseline justify-between text-sm">
        <span className="text-slate-600 dark:text-slate-400">{label}</span>
        <span className="tabular-nums text-slate-900 dark:text-slate-100">{ofLimit(used, limit)}</span>
      </div>
      {share !== null && (
        <div className="mt-2 flex h-9 gap-1" role="meter" aria-label={label} aria-valuenow={share} aria-valuemin={0} aria-valuemax={100}>
          {share > 0 && <div style={{ flexGrow: share, flexBasis: 0 }} className={cn('flex items-center rounded-full px-3 text-xs', tone === 'ok' ? 'bg-brand-300 text-slate-900' : tone === 'warn' ? 'bg-amber-500 text-white' : 'bg-red-600 text-white')}>{share}%</div>}
          {share < 100 && <div style={{ flexGrow: 100 - share, flexBasis: 0 }} className="rounded-full bg-ink/85 dark:bg-white/15" />}
        </div>
      )}
    </div>
  );
}

/** For the owner: seats and companies against the plan. */
export function PlanCard({ o }: { o: OrganizationSummary }) {
  const share = usedShare(o.seatsUsed, o.seatLimit);
  return (
    <Card className="flex flex-col p-6">
      <div className="flex items-start justify-between">
        <h2 className="text-xl font-normal tracking-tight text-slate-900 dark:text-slate-100">Plan usage</h2>
        <span className="text-4xl font-extralight tabular-nums text-slate-900 dark:text-slate-50">{share === null ? '∞' : `${share}%`}</span>
      </div>
      <p className="text-sm text-slate-500">of seats in use</p>
      <div className="mt-6 space-y-5">
        <Meter label="Seats" used={o.seatsUsed} limit={o.seatLimit} />
        <Meter label="Companies" used={o.companiesUsed} limit={o.companyLimit} />
      </div>
      <Link href="/app/organization" className="mt-auto pt-6 text-sm text-slate-600 underline-offset-4 hover:underline dark:text-slate-300">See subscription</Link>
    </Card>
  );
}

/** What is waiting for a decision, by kind, each linking to its list: the one dark card. */
export function PendingCard({ k }: { k: CompanyKpis }) {
  const kinds = PENDING.filter((p) => k.pending[p.key] > 0).length;
  return (
    <DarkCard className="flex flex-col p-6">
      <div className="flex items-baseline justify-between gap-3">
        <h2 className="text-xl font-normal tracking-tight">Waiting for you</h2>
        <span className="text-4xl font-extralight tabular-nums">{formatNumber(k.pending.total)}</span>
      </div>
      <p className="text-sm text-slate-400">{k.pending.total === 0 ? 'Nothing is waiting.' : `${kinds} kind${kinds === 1 ? '' : 's'} of request in ${k.companyName}`}</p>
      <ul className="mt-5 space-y-1.5">
        {PENDING.map((p) => {
          const count = k.pending[p.key];
          const Icon = p.icon;
          const row = (
            <span className="flex items-center gap-3 rounded-2xl px-2 py-2">
              <span className={cn('flex h-10 w-10 shrink-0 items-center justify-center rounded-full', count > 0 ? 'bg-white text-slate-900' : 'bg-white/10 text-slate-400')}>
                <Icon className="h-4 w-4" aria-hidden />
              </span>
              <span className={cn('flex-1 text-sm', count > 0 ? 'text-slate-100' : 'text-slate-500')}>{p.label}</span>
              {count > 0
                ? <span className="flex items-center gap-1"><span className="flex h-6 min-w-6 items-center justify-center rounded-full bg-brand-300 px-1.5 text-xs font-medium tabular-nums text-slate-900">{formatNumber(count)}</span><ChevronRight className="h-4 w-4 text-slate-500" aria-hidden /></span>
                : <span className="h-5 w-5 rounded-full bg-white/10" aria-label="None" />}
            </span>
          );
          return <li key={p.key}>{count > 0 ? <Link href={p.href} className="block rounded-2xl hover:bg-white/5">{row}</Link> : row}</li>;
        })}
      </ul>
    </DarkCard>
  );
}

/** For the owner: every company side by side. */
export function OrganizationCard({ o }: { o: OrganizationSummary }) {
  return (
    <Card className="overflow-hidden">
      <div className="flex flex-wrap items-end justify-between gap-3 px-6 pb-2 pt-6">
        <div>
          <h2 className="text-xl font-normal tracking-tight text-slate-900 dark:text-slate-100">Companies</h2>
          <p className="mt-0.5 text-sm text-slate-500">{formatNumber(o.headcount)} active employees · {formatNumber(o.presentToday)} in today · {formatNumber(o.pendingApprovals)} waiting</p>
        </div>
        <p className="text-xs text-slate-500">Switch company under the menu to work in another one.</p>
      </div>
      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-xs text-slate-500">
              <th className="px-6 py-3 font-normal">Company</th>
              <th className="px-6 py-3 text-right font-normal">Headcount</th>
              <th className="px-6 py-3 text-right font-normal">Attendance today</th>
              <th className="px-6 py-3 text-right font-normal">Waiting</th>
              <th className="px-6 py-3 font-normal">Payroll</th>
            </tr>
          </thead>
          <tbody>
            {o.companies.map((c) => (
              <tr key={c.uuid} className={cn('border-t border-dashed border-slate-900/10 dark:border-white/10', !c.isActive && 'text-slate-400')}>
                <td className="px-6 py-3">
                  <span className="text-slate-900 dark:text-slate-100">{c.name}</span>
                  {c.isCurrent && <span className="ml-2"><Badge tone="info">This company</Badge></span>}
                  {!c.isActive && <span className="ml-2"><Badge>Deactivated</Badge></span>}
                </td>
                <td className="px-6 py-3 text-right tabular-nums">{formatNumber(c.headcount)}</td>
                <td className="px-6 py-3 text-right tabular-nums">{percent(c.attendanceRate)}</td>
                <td className="px-6 py-3 text-right tabular-nums">{formatNumber(c.pendingApprovals)}</td>
                <td className="px-6 py-3">{c.payroll ? <span className="flex items-center gap-2">{periodLabel(c.payroll.month, c.payroll.year)} <PayrollStatusBadge status={c.payroll.status} /></span> : <span className="text-slate-400">—</span>}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Card>
  );
}
