'use client';

import { RotateCcw } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Input } from '@workora/shared/components/ui/input';
import { amount, valueText } from '../format';
import { SettingMessages as Msg } from '../messages';
import type { CompanySetting } from '../types';

/** One setting: its label and description, the value (an input when it can be changed), the usual value and the bounds. */
export function SettingRow({ setting: s, draft, error, canManage, onChange }: {
  setting: CompanySetting; draft: string; error?: string; canManage: boolean; onChange: (text: string) => void;
}) {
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
        <p className="mt-1 text-xs text-slate-500">{Msg.Usual(valueText(s, s.defaultValue))}{!s.isSwitch && <> · {Msg.Range(amount(s.min), amount(s.max))}</>}</p>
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
                  <Input id={id} type="number" inputMode="decimal" min={s.min} max={s.max} step={s.wholeNumber ? 1 : 0.25}
                    value={draft} onChange={(e) => onChange(e.target.value)} aria-invalid={!!error} aria-describedby={error ? `${id}-error` : undefined} />
                  {s.unit !== '₹' && <span className="shrink-0 text-sm text-slate-500">{s.unit}</span>}
                </>
              )}
              <Button variant="ghost" size="icon" aria-label={`${Msg.Reset}: ${s.label}`} title={Msg.Reset} disabled={!differs}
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
