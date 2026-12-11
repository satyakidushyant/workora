'use client';

import Link from 'next/link';
import { Cake, CalendarHeart, Megaphone, PartyPopper, Pin, UsersRound } from 'lucide-react';
import type { ComponentType, ReactNode } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card } from '@workora/shared/components/ui/card';
import { Avatar } from '@workora/shared/components/ui/display';
import { formatDate } from '@workora/shared/lib/utils';
import { cn } from '@workora/shared/lib/utils';
import { HolidayTypeLabels } from '@/features/holidays/messages';
import { LeaveStatusBadge } from '@/features/leave/components/leave-status';
import { whenLabel, yearsLabel, type MyPeople } from '../people';

function Widget({ icon: Icon, title, tone, action, children, className }: {
  icon: ComponentType<{ className?: string }>; title: string; tone: string; action?: ReactNode; children: ReactNode; className?: string;
}) {
  return (
    <Card className={cn('flex flex-col p-5', className)}>
      <div className="mb-3 flex items-center gap-2.5">
        <span className={cn('flex h-8 w-8 items-center justify-center rounded-xl', tone)}><Icon className="h-4 w-4" /></span>
        <h2 className="text-base font-medium text-slate-900 dark:text-slate-100">{title}</h2>
        {action && <div className="ml-auto">{action}</div>}
      </div>
      <div className="flex-1">{children}</div>
    </Card>
  );
}

const Quiet = ({ children }: { children: ReactNode }) => <p className="py-6 text-center text-sm text-slate-500">{children}</p>;

function PersonRow({ name, designation, photoUrl, right, highlight }: { name: string; designation: string | null; photoUrl?: string | null; right: ReactNode; highlight?: boolean }) {
  return (
    <li className={cn('flex items-center gap-3 rounded-2xl px-2.5 py-2', highlight && 'bg-brand-200/40 dark:bg-white/[0.06]')}>
      <Avatar name={name} src={photoUrl} size="sm" />
      <div className="min-w-0 flex-1">
        <p className="truncate text-sm font-medium text-slate-900 dark:text-slate-100">{name}</p>
        {designation && <p className="truncate text-xs text-slate-500">{designation}</p>}
      </div>
      <div className="shrink-0 text-right text-xs">{right}</div>
    </li>
  );
}

export function AnnouncementsWidget({ p }: { p: MyPeople }) {
  return (
    <Widget icon={Megaphone} title="Announcements" tone="bg-sky-500/10 text-sky-600 dark:text-sky-300">
      {p.announcements.length === 0 ? <Quiet>No announcements right now.</Quiet> : (
        <ul className="divide-y divide-slate-900/5 dark:divide-white/10">
          {p.announcements.map((a) => (
            <li key={a.uuid} className="py-3 first:pt-0 last:pb-0">
              <div className="flex items-center gap-2">
                {a.isPinned && <Pin className="h-3.5 w-3.5 shrink-0 text-slate-500" aria-label="Pinned" />}
                <p className="font-medium text-slate-900 dark:text-slate-100">{a.title}</p>
                <span className="ml-auto shrink-0 text-xs text-slate-500">{formatDate(a.startsOn, 'dd MMM')}</span>
              </div>
              <p className="mt-1 line-clamp-3 whitespace-pre-line text-sm text-slate-600 dark:text-slate-400">{a.body}</p>
            </li>
          ))}
        </ul>
      )}
    </Widget>
  );
}

export function BirthdaysWidget({ p }: { p: MyPeople }) {
  return (
    <Widget icon={Cake} title="Upcoming birthdays" tone="bg-pink-500/10 text-pink-600 dark:text-pink-300">
      {p.birthdays.length === 0 ? <Quiet>No birthdays in the next 30 days.</Quiet> : (
        <ul className="space-y-1">
          {p.birthdays.map((b) => (
            <PersonRow key={b.employeeUuid} name={b.name} designation={b.designation} photoUrl={b.photoUrl} highlight={b.isToday}
              right={<><p className="font-medium text-slate-900 dark:text-slate-100">{formatDate(b.date, 'dd MMM')}</p><p className={b.isToday ? 'text-pink-600 dark:text-pink-300' : 'text-slate-500'}>{b.isToday ? 'Today' : whenLabel(b.daysAway)}</p></>} />
          ))}
        </ul>
      )}
    </Widget>
  );
}

export function AnniversariesWidget({ p }: { p: MyPeople }) {
  return (
    <Widget icon={PartyPopper} title="Work anniversaries" tone="bg-amber-500/10 text-amber-600 dark:text-amber-300">
      {p.anniversaries.length === 0 ? <Quiet>No work anniversaries in the next 30 days.</Quiet> : (
        <ul className="space-y-1">
          {p.anniversaries.map((a) => (
            <PersonRow key={a.employeeUuid} name={a.name} designation={a.designation} photoUrl={a.photoUrl} highlight={a.isToday}
              right={<><p className="font-medium text-slate-900 dark:text-slate-100">{formatDate(a.date, 'dd MMM')} · {yearsLabel(a.years)}</p><p className={a.isToday ? 'text-amber-600 dark:text-amber-300' : 'text-slate-500'}>{whenLabel(a.daysAway)}</p></>} />
          ))}
        </ul>
      )}
    </Widget>
  );
}

export function HolidaysWidget({ p }: { p: MyPeople }) {
  return (
    <Widget icon={CalendarHeart} title="Upcoming holidays" tone="bg-rose-500/10 text-rose-600 dark:text-rose-300"
      action={<Link href="/app/holidays" className="text-xs text-slate-500 hover:text-slate-900 dark:hover:text-slate-100">All holidays</Link>}>
      {p.holidays.length === 0 ? <Quiet>No holidays coming up.</Quiet> : (
        <ul className="space-y-2">
          {p.holidays.map((h) => (
            <li key={`${h.date}-${h.name}`} className="flex items-center gap-3 rounded-2xl bg-white/50 px-3 py-2 dark:bg-white/[0.04]">
              <div className="w-10 shrink-0 text-center">
                <p className="text-lg font-semibold leading-none tabular-nums text-rose-600 dark:text-rose-300">{formatDate(h.date, 'dd')}</p>
                <p className="mt-0.5 text-[11px] uppercase text-slate-500">{formatDate(h.date, 'MMM')}</p>
              </div>
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-medium text-slate-900 dark:text-slate-100">{h.name}</p>
                <p className="text-xs text-slate-500">{HolidayTypeLabels[h.type] ?? ''} · {h.dayOfWeek}</p>
              </div>
            </li>
          ))}
        </ul>
      )}
    </Widget>
  );
}

export function OutTodayWidget({ p }: { p: MyPeople }) {
  return (
    <Widget icon={UsersRound} title="Out today" tone="bg-violet-500/10 text-violet-600 dark:text-violet-300">
      {p.outToday.length === 0 ? <Quiet>Everyone is in today.</Quiet> : (
        <ul className="space-y-1">
          {p.outToday.map((o) => (
            <PersonRow key={o.employeeUuid} name={o.name} designation={o.designation}
              right={<Badge tone={o.reason === 'leave' ? 'info' : 'warning'}>{o.reason === 'leave' ? (o.detail ?? 'On leave') : 'Field visit'}</Badge>} />
          ))}
        </ul>
      )}
    </Widget>
  );
}

export function RecentLeavesWidget({ p }: { p: MyPeople }) {
  return (
    <Card className="overflow-hidden p-0">
      <div className="flex items-center justify-between px-5 pt-5">
        <h2 className="text-base font-medium text-slate-900 dark:text-slate-100">My recent leaves</h2>
        <Link href="/app/leave" className="text-xs text-slate-500 hover:text-slate-900 dark:hover:text-slate-100">All requests</Link>
      </div>
      {p.recentLeaves.length === 0 ? <Quiet>You haven’t asked for leave yet.</Quiet> : (
        <div className="overflow-x-auto px-2 pb-3 pt-2">
          <table className="w-full text-sm">
            <thead className="text-left text-xs text-slate-500">
              <tr><th className="px-3 py-2 font-normal">Type</th><th className="px-3 py-2 font-normal">From</th><th className="px-3 py-2 font-normal">To</th><th className="px-3 py-2 text-right font-normal">Days</th><th className="px-3 py-2 font-normal">Status</th></tr>
            </thead>
            <tbody className="divide-y divide-slate-900/5 dark:divide-white/10">
              {p.recentLeaves.map((l, i) => (
                <tr key={l.uuid ?? l.id ?? i}>
                  <td className="px-3 py-2.5"><span className="rounded-lg bg-slate-900/5 px-2 py-0.5 text-xs font-medium dark:bg-white/10" title={l.leaveTypeName}>{l.leaveTypeCode}</span></td>
                  <td className="px-3 py-2.5 tabular-nums">{formatDate(l.fromDate, 'dd MMM yyyy')}</td>
                  <td className="px-3 py-2.5 tabular-nums">{formatDate(l.toDate, 'dd MMM yyyy')}</td>
                  <td className="px-3 py-2.5 text-right tabular-nums">{l.days}</td>
                  <td className="px-3 py-2.5"><LeaveStatusBadge status={l.status} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </Card>
  );
}
