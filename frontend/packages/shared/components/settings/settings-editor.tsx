'use client';

import { useEffect, useMemo, useState } from 'react';
import { Card } from '../ui/card';
import { SettingMessages as Msg } from '../../constants/messages';
import { ApiError } from '../../lib/api-error';
import { changedValues, draftProblem } from '../../lib/settings';
import { toast } from '../../store/toast.store';
import type { CompanySettings, CompanySettingValue } from '../../types/settings';
import { SettingRow, type SettingLabels } from './setting-row';

const draftsOf = (d: CompanySettings) => Object.fromEntries(d.groups.flatMap((g) => g.items).map((s) => [s.key, String(s.value)]));

/**
 * What is typed into a settings page and saving it: only changed values are sent, each is checked first, and the API's field errors are
 * shown under their settings. `onSaved` gets the settings as saved (to update the cache).
 */
export function useSettingsEditor(data: CompanySettings | undefined, save: (values: CompanySettingValue[]) => Promise<CompanySettings>,
  onSaved: (saved: CompanySettings) => unknown, savedMessage: string) {
  const [drafts, setDrafts] = useState<Record<string, string>>({});
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (data) { setDrafts(draftsOf(data)); setErrors({}); }
  }, [data]);

  const items = useMemo(() => data?.groups.flatMap((g) => g.items) ?? [], [data]);
  const dirty = items.some((s) => drafts[s.key] !== undefined && drafts[s.key] !== String(s.value));

  const onChange = (key: string, text: string) => {
    setDrafts((d) => ({ ...d, [key]: text }));
    setErrors((e) => Object.fromEntries(Object.entries(e).filter(([k]) => k !== key)));
  };

  const discard = () => { if (data) { setDrafts(draftsOf(data)); setErrors({}); } };

  const submit = async () => {
    const found: Record<string, string> = {};
    for (const s of items) {
      const problem = draftProblem(s, drafts[s.key] ?? '');
      if (problem) found[s.key] = problem;
    }
    if (Object.keys(found).length > 0) { setErrors(found); toast.error(Msg.FixErrors); return; }
    const values = changedValues(items, drafts);
    if (values.length === 0) { toast.info(Msg.NothingChanged); return; }
    setSaving(true);
    try {
      await onSaved(await save(values));
      toast.success(savedMessage);
    } catch (e) {
      const err = ApiError.from(e);
      if (err.fieldErrors.length > 0) setErrors(Object.fromEntries(err.fieldErrors.map((f) => [f.field, f.message])));
      toast.error(err.message);
    } finally {
      setSaving(false);
    }
  };

  return { drafts, errors, saving, dirty, onChange, discard, submit };
}

/** The settings by group, one card per group. */
export function SettingGroups({ data, drafts, errors, onChange, labels }: {
  data: CompanySettings; drafts: Record<string, string>; errors: Record<string, string>; onChange: (key: string, text: string) => void;
  labels?: SettingLabels;
}) {
  return (
    <div className="space-y-6">
      {data.groups.map((g) => (
        <section key={g.name} aria-labelledby={`group-${g.name}`}>
          <h2 id={`group-${g.name}`} className="mb-2 text-sm font-semibold text-slate-900 dark:text-slate-100">{g.name}</h2>
          <Card className="divide-y divide-slate-100 dark:divide-slate-800">
            {g.items.map((s) => (
              <SettingRow key={s.key} setting={s} draft={drafts[s.key] ?? String(s.value)} error={errors[s.key]}
                canManage={data.canManage} onChange={(t) => onChange(s.key, t)} labels={labels} />
            ))}
          </Card>
        </section>
      ))}
    </div>
  );
}
