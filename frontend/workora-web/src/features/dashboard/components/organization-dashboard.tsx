'use client';

import Link from 'next/link';
import { ChevronRight } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, CardHeader, Stat } from '@workora/shared/components/ui/card';
import { cn, formatNumber } from '@workora/shared/lib/utils';
import { PayrollStatusBadge } from '@/features/payroll/components/payroll-status';
import { periodLabel } from '@/features/payroll/format';
import { ofLimit, percent, usageTone, usedShare } from '../format';
import type { CompanyKpis, OrganizationSummary } from '../services/dashboard.service';

const PENDING: { key: keyof Omit<CompanyKpis['pending'], 'total'>; label: string; href: string }[] = [
  { key: 'leave', label: 'Leave requests', href: '/app/leave' },
  { key: 'expenses', label: 'Expense claims', href: '/app/expenses' },
  { key: 'loans', label: 'Loan requests', href: '/app/loans' },
  { key: 'overtime', label: 'Overtime requests', href: '/app/overtime' },
  { key: 'corrections', label: 'Attendance corrections', href: '/app/attendance/corrections' },
  { key: 'declarations', label: 'Tax declarations', href: '/app/compliance/declarations' },
];

/** The active company's figures: headcount, today's attendance, payroll, pending requests and vacancies. */
export function CompanyKpiTiles({ k }: { k: CompanyKpis }) {
  const expected = Math.max(0, k.headcount - k.onLeaveToday);
  return (
    <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
      <Stat label="Headcount" value={formatNumber(k.headcount)} hint="Active employees" />
      <Stat label="Attendance today" value={percent(k.attendanceRate)}
        hint={`${formatNumber(k.presentToday)} of ${formatNumber(expected)} in · ${formatNumber(k.onLeaveToday)} on leave`} />
      <Stat label="Payroll" value={k.payroll ? periodLabel(k.payroll.month, k.payroll.year) : '—'}
        hint={k.payroll ? <PayrollStatusBadge status={k.payroll.status} /> : 'No payroll run yet'} />
      <Stat label="Pending approvals" value={formatNumber(k.pending.total)} hint={k.pending.total === 0 ? 'Nothing waiting' : 'See below'} />
      <Stat label="Open vacancies" value={formatNumber(k.openings)} hint={`${formatNumber(k.openJobs)} job posting${k.openJobs === 1 ? '' : 's'} open`} />
    </div>
  );
}

/** What is waiting for a decision, by kind, each linking to its list. */
export function PendingCard({ k }: { k: CompanyKpis }) {
  return (
    <Card>
      <CardHeader title="Waiting for a decision" description={k.pending.total === 0 ? 'Nothing is waiting.' : `${formatNumber(k.pending.total)} in ${k.companyName}`} />
      <ul className="divide-y divide-slate-100 dark:divide-slate-800">
        {PENDING.map((p) => {
          const count = k.pending[p.key];
          const row = (
            <span className="flex items-center justify-between px-4 py-2.5 text-sm">
              <span className={count > 0 ? 'text-slate-900 dark:text-slate-100' : 'text-slate-500'}>{p.label}</span>
              <span className="flex items-center gap-2">
                {count > 0 ? <Badge tone="warning">{formatNumber(count)}</Badge> : <span className="text-slate-400">0</span>}
                {count > 0 && <ChevronRight className="h-4 w-4 text-slate-400" aria-hidden />}
              </span>
            </span>
          );
          return <li key={p.key}>{count > 0 ? <Link href={p.href} className="block hover:bg-slate-50 dark:hover:bg-slate-900">{row}</Link> : row}</li>;
        })}
      </ul>
    </Card>
  );
}

function Usage({ label, used, limit }: { label: string; used: number; limit: number | null }) {
  const share = usedShare(used, limit);
  const tone = usageTone(share);
  return (
    <div>
      <div className="flex items-baseline justify-between text-sm">
        <span className="text-slate-500">{label}</span>
        <span className="font-medium tabular-nums text-slate-900 dark:text-slate-100">{ofLimit(used, limit)}</span>
      </div>
      {share !== null && (
        <div className="mt-2 h-2 rounded-full bg-slate-100 dark:bg-slate-800" role="meter" aria-label={label} aria-valuenow={share} aria-valuemin={0} aria-valuemax={100}>
          <div className={cn('h-2 rounded-full', tone === 'ok' ? 'bg-brand-600' : tone === 'warn' ? 'bg-amber-500' : 'bg-red-600')} style={{ width: `${share}%` }} />
        </div>
      )}
    </div>
  );
}

/** For the owner: seats and companies against the plan, and every company side by side. */
export function OrganizationCard({ o }: { o: OrganizationSummary }) {
  return (
    <Card>
      <CardHeader title="Organization" description={`${formatNumber(o.headcount)} active employees · ${formatNumber(o.presentToday)} in today · ${formatNumber(o.pendingApprovals)} waiting`} />
      <div className="grid gap-6 border-b border-slate-200 p-4 sm:grid-cols-2 dark:border-slate-800">
        <Usage label="Seats used" used={o.seatsUsed} limit={o.seatLimit} />
        <Usage label="Companies" used={o.companiesUsed} limit={o.companyLimit} />
      </div>
      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-xs font-medium text-slate-500">
              <th className="px-4 py-2">Company</th>
              <th className="px-4 py-2 text-right">Headcount</th>
              <th className="px-4 py-2 text-right">Attendance today</th>
              <th className="px-4 py-2 text-right">Waiting</th>
              <th className="px-4 py-2">Payroll</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
            {o.companies.map((c) => (
              <tr key={c.uuid} className={c.isActive ? undefined : 'text-slate-400'}>
                <td className="px-4 py-2">
                  <span className="font-medium text-slate-900 dark:text-slate-100">{c.name}</span>
                  {c.isCurrent && <span className="ml-2 text-xs text-slate-500">(this company)</span>}
                  {!c.isActive && <span className="ml-2"><Badge>Deactivated</Badge></span>}
                </td>
                <td className="px-4 py-2 text-right tabular-nums">{formatNumber(c.headcount)}</td>
                <td className="px-4 py-2 text-right tabular-nums">{percent(c.attendanceRate)}</td>
                <td className="px-4 py-2 text-right tabular-nums">{formatNumber(c.pendingApprovals)}</td>
                <td className="px-4 py-2">{c.payroll ? <span className="flex items-center gap-2">{periodLabel(c.payroll.month, c.payroll.year)} <PayrollStatusBadge status={c.payroll.status} /></span> : <span className="text-slate-400">—</span>}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="border-t border-slate-200 px-4 py-3 text-xs text-slate-500 dark:border-slate-800">Switch company in the top bar to work in another company.</p>
    </Card>
  );
}
