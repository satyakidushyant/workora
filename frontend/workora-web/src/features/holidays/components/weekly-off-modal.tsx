'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { weeklyDaysProblem } from '../format';
import { useRefreshHolidays } from '../hooks/useHolidays';
import { HolidayMessages as Msg } from '../messages';
import { holidaysService as svc } from '../services/holidays.service';
import type { WeeklyOff } from '../types';
import { alternateSaturdaysFor, WeeklyDaysFields } from './weekly-days-fields';

/** Choose the company's days off every week. */
export function WeeklyOffModal({ value, open, onOpenChange }: { value: WeeklyOff; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshHolidays();
  const [days, setDays] = useState<number[]>(value.days);
  const [alternate, setAlternate] = useState(value.alternateSaturdays);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (open) { setDays(value.days); setAlternate(value.alternateSaturdays); setError(null); } }, [open, value]);

  const problem = weeklyDaysProblem(days);

  const save = async () => {
    setBusy(true);
    setError(null);
    try {
      await svc.setWeeklyOff({ days, alternateSaturdays: alternateSaturdaysFor(days, alternate) });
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
        <WeeklyDaysFields days={days} alternate={alternate} onDaysChange={setDays} onAlternateChange={setAlternate} />
      </div>
    </Modal>
  );
}
