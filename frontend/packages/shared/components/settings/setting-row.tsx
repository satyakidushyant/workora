'use client';

import { RotateCcw } from 'lucide-react';
import { Badge } from '../ui/badge';
import { Button } from '../ui/button';
import { Checkbox } from '../ui/checkbox';
import { Input } from '../ui/input';
import { SettingMessages as Msg } from '../../constants/messages';
import { rangeText, valueText } from '../../lib/settings';
import type { CompanySetting } from '../../types/settings';

/** How the usual value and the button that goes back to it are named; the admin panel calls the usual value "built in". */
export interface SettingLabels {
  usual?: (text: string) => string;
  reset?: string;
}

/** One setting: its label and description, the value (an input when it can be changed), the usual value and the bounds. */
export function SettingRow({ setting: s, draft, error, canManage, onChange, labels }: {
  setting: CompanySetting; draft: string; error?: string; canManage: boolean; onChange: (text: string) => void; labels?: SettingLabels;
}) {
  const usual = labels?.usual ?? Msg.Usual;
  const reset = labels?.reset ?? Msg.Reset;
  const id = `setting-${s.key}`;
  const differs = draft.trim() !== '' && Number(draft) !== s.defaultValue;
  return (
    <div className="grid gap-3 px-5 py-4 sm:grid-cols-[1fr_16rem] sm:items-start">
      <div className="min-w-0">
        <div className="flex flex-wrap items-center gap-2">
          <label htmlFor={id} className="font-medium text-slate-900 dark:text-slate-100">{s.label}</label>
          {!s.isDefault && <Badge tone="info">{Msg.Changed}</Badge>}
        </div>
        <p className="text-sm text-slate-500">{s.description}</p>
        <p className="mt-1 text-xs text-slate-500">{usual(valueText(s, s.defaultValue))}{!s.isSwitch && <> · {rangeText(s)}</>}</p>
      </div>
      <div>
        {canManage ? (
          <>
            <div className="flex items-center gap-2">
              {s.isSwitch ? (
                <Checkbox id={id} label={Msg.On} className="flex-1" checked={draft.trim() === '1'} onChange={(e) => onChange(e.target.checked ? '1' : '0')} />
              ) : (
                <>
                  {s.unit === '₹' && <span className="text-sm text-slate-500">₹</span>}
                  <Input id={id} type="number" inputMode="decimal" min={s.zeroText ? 0 : s.min} max={s.max} step={s.wholeNumber ? 1 : 0.25}
                    value={draft} onChange={(e) => onChange(e.target.value)} aria-invalid={!!error} aria-describedby={error ? `${id}-error` : undefined} />
                  {s.unit !== '₹' && <span className="shrink-0 text-sm text-slate-500">{s.unit}</span>}
                </>
              )}
              <Button variant="ghost" size="icon" aria-label={`${reset}: ${s.label}`} title={reset} disabled={!differs}
                onClick={() => onChange(String(s.defaultValue))}>
                <RotateCcw className="h-4 w-4" aria-hidden />
              </Button>
            </div>
            {error && <p id={`${id}-error`} role="alert" className="mt-1 text-xs text-red-600">{error}</p>}
          </>
        ) : (
          <p id={id} className="font-medium text-slate-900 dark:text-slate-100 sm:text-right">{valueText(s, s.value)}</p>
        )}
      </div>
    </div>
  );
}
