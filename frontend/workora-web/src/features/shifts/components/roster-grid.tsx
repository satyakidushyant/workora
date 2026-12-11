'use client';

import Link from 'next/link';
import { cn, formatDate } from '@workora/shared/lib/utils';
import type { RosterGrid, Shift } from '../types';
import { OFF_TONE, shiftTone } from './rotation-chips';

/** The month as a grid: a row per employee, a cell per day with the shift code, Off, or nothing (FR-20.3). */
export function RosterGridTable({ grid, shifts }: { grid: RosterGrid; shifts: Shift[] | undefined }) {
  const usedShifts = (shifts ?? []).filter((s) => grid.employees.some((e) => e.cells.some((c) => c.shiftId === s.id)));
  return (
    <div>
      <div className="flex flex-wrap items-center gap-x-4 gap-y-2 border-b border-slate-900/5 px-6 py-3 text-xs text-slate-600 dark:border-white/5 dark:text-slate-400" aria-label="Legend">
        {usedShifts.map((s) => (
          <span key={s.id} className="flex items-center gap-1.5">
            <span className={cn('flex h-5 min-w-5 items-center justify-center rounded-full px-1 text-[10px] font-medium', shiftTone(s.id, shifts))}>{s.code}</span>{s.name}
          </span>
        ))}
        <span className="flex items-center gap-1.5"><span className={cn('h-5 w-7 rounded-full', OFF_TONE)} />Day off</span>
        <span className="flex items-center gap-1.5"><span className="h-5 w-5 rounded-md bg-brand-100 dark:bg-brand-950" />Holiday</span>
      </div>
      <div className="overflow-x-auto">
        <table className="w-max min-w-full border-separate border-spacing-0 text-xs">
          <thead>
            <tr>
              <th scope="col" className="sticky left-0 z-10 min-w-52 bg-white/80 px-4 py-2 text-left font-normal text-slate-500 backdrop-blur dark:bg-slate-900/80">Employee</th>
              {grid.days.map((d) => {
                const date = new Date(`${d.date}T00:00:00`);
                const weekend = date.getDay() === 0 || date.getDay() === 6;
                return (
                  <th key={d.date} scope="col" title={d.holidayName ?? formatDate(d.date, 'EEEE d MMM')}
                    className={cn('w-9 px-0.5 py-2 text-center font-normal', d.isHoliday ? 'bg-brand-100/80 text-slate-900 dark:bg-brand-950 dark:text-brand-200' : weekend ? 'text-slate-400' : 'text-slate-500')}>
                    <span className="block text-[10px]">{formatDate(d.date, 'EEEEE')}</span>
                    <span className="block tabular-nums">{date.getDate()}</span>
                  </th>
                );
              })}
            </tr>
          </thead>
          <tbody>
            {grid.employees.map((e) => (
              <tr key={e.employeeId} className="group">
                <th scope="row" className="sticky left-0 z-10 border-t border-dashed border-slate-900/10 bg-white/80 px-4 py-1.5 text-left font-normal backdrop-blur group-hover:bg-brand-50 dark:border-white/10 dark:bg-slate-900/80">
                  <Link href={`/app/employees/${e.employeeId}`} className="block truncate text-sm text-slate-900 hover:underline dark:text-slate-100">{e.employeeName}</Link>
                  <span className="block truncate text-[11px] text-slate-500">{e.employeeCode}{e.rosterName ? ` · ${e.rosterName}` : e.departmentName ? ` · ${e.departmentName}` : ''}</span>
                </th>
                {e.cells.map((c, i) => {
                  const day = grid.days[i];
                  const label = c.kind === 'off' ? `Day off${c.shiftName ? ` (${c.shiftName} assigned)` : ''}` : c.kind === 'shift' ? c.shiftName ?? '' : 'No shift';
                  return (
                    <td key={c.date} title={`${e.employeeName}, ${formatDate(c.date, 'EEE d MMM')}: ${label}${day?.holidayName ? ` · ${day.holidayName}` : ''}`}
                      className={cn('border-t border-dashed border-slate-900/10 px-0.5 py-1.5 text-center group-hover:bg-brand-50/60 dark:border-white/10', day?.isHoliday && 'bg-brand-100/50 dark:bg-brand-950/60')}>
                      {c.kind === 'shift' && <span className={cn('mx-auto flex h-6 w-8 items-center justify-center rounded-full text-[10px] font-medium', shiftTone(c.shiftId, shifts))}>{c.shiftCode}</span>}
                      {c.kind === 'off' && <span className={cn('mx-auto flex h-6 w-8 items-center justify-center rounded-full text-[10px]', OFF_TONE)}>Off</span>}
                      {c.kind === 'none' && <span className="text-slate-300 dark:text-slate-600" aria-hidden>·</span>}
                    </td>
                  );
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
