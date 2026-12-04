'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshHolidays } from '../hooks/useHolidays';
import { DayNames, HolidayMessages as Msg } from '../messages';
import { holidaysService as svc } from '../services/holidays.service';
import type { WeeklyOff } from '../types';

const MondayFirst = [1, 2, 3, 4, 5, 6, 0];
const Saturday = 6;

/** Choose the days off every week. */
export function WeeklyOffModal({ value, open, onOpenChange }: { value: WeeklyOff; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshHolidays();
  const [days, setDays] = useState<number[]>(value.days);
  const [alternate, setAlternate] = useState(value.alternateSaturdays);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (open) { setDays(value.days); setAlternate(value.alternateSaturdays); setError(null); } }, [open, value]);

  const toggle = (d: number) => setDays((list) => (list.includes(d) ? list.filter((x) => x !== d) : [...list, d]));
  const problem = days.length === 0 ? Msg.ChooseOneDay : days.length === 7 ? Msg.NotEveryDay : null;
  const saturdayOff = days.includes(Saturday);

  const save = async () => {
    setBusy(true);
    setError(null);
    try {
      await svc.setWeeklyOff({ days, alternateSaturdays: alternate && !saturdayOff });
      toast.success(Msg.WeeklyOffSaved);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.WeeklyOffTitle} description={Msg.WeeklyOffHelp}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button loading={busy} disabled={!!problem} onClick={save}>{Msg.Save}</Button></>}>
      <div className="space-y-3">
        {(error || problem) && <p role="alert" className="text-sm text-red-600">{error ?? problem}</p>}
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
          {MondayFirst.map((d) => <Checkbox key={d} label={DayNames[d]} checked={days.includes(d)} onChange={() => toggle(d)} />)}
        </div>
        <Checkbox label={Msg.AlternateSaturdays} checked={alternate && !saturdayOff} disabled={saturdayOff} onChange={(e) => setAlternate(e.target.checked)} />
      </div>
    </Modal>
  );
}
