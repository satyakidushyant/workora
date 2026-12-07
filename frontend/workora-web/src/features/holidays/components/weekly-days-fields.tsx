'use client';

import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { DayNames, HolidayMessages as Msg } from '../messages';

const MondayFirst = [1, 2, 3, 4, 5, 6, 0];
const Saturday = 6;

/** Days off every week (Monday first) and the alternate-Saturday option. */
export function WeeklyDaysFields({ days, alternate, onDaysChange, onAlternateChange }: {
  days: number[]; alternate: boolean; onDaysChange: (d: number[]) => void; onAlternateChange: (v: boolean) => void;
}) {
  const toggle = (d: number) => onDaysChange(days.includes(d) ? days.filter((x) => x !== d) : [...days, d]);
  const saturdayOff = days.includes(Saturday);
  return (
    <>
      <div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
        {MondayFirst.map((d) => <Checkbox key={d} label={DayNames[d]} checked={days.includes(d)} onChange={() => toggle(d)} />)}
      </div>
      <Checkbox label={Msg.AlternateSaturdays} checked={alternate && !saturdayOff} disabled={saturdayOff} onChange={(e) => onAlternateChange(e.target.checked)} />
    </>
  );
}

/** Alternate Saturdays only count when Saturday is not off every week. */
export const alternateSaturdaysFor = (days: number[], alternate: boolean) => alternate && !days.includes(Saturday);
