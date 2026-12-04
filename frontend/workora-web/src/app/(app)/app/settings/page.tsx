'use client';

import { useEffect, useMemo, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { SettingRow } from '@/features/settings/components/setting-row';
import { changedValues, draftProblem } from '@/features/settings/format';
import { useCompanySettings } from '@/features/settings/hooks/useCompanySettings';
import { SettingMessages as Msg } from '@/features/settings/messages';
import { settingsService as svc } from '@/features/settings/services/settings.service';
import type { CompanySettings } from '@/features/settings/types';

const draftsOf = (d: CompanySettings) => Object.fromEntries(d.groups.flatMap((g) => g.items).map((s) => [s.key, String(s.value)]));

export default function SettingsPage() {
  const { data, error, isLoading, mutate } = useCompanySettings();
  const [drafts, setDrafts] = useState<Record<string, string>>({});
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [saving, setSaving] = useState(false);
  const canManage = data?.canManage ?? false;

  useEffect(() => {
    if (data) { setDrafts(draftsOf(data)); setErrors({}); }
  }, [data]);

  const items = useMemo(() => data?.groups.flatMap((g) => g.items) ?? [], [data]);
  const dirty = items.some((s) => drafts[s.key] !== undefined && drafts[s.key] !== String(s.value));

  const onChange = (key: string, text: string) => {
    setDrafts((d) => ({ ...d, [key]: text }));
    setErrors((e) => Object.fromEntries(Object.entries(e).filter(([k]) => k !== key)));
  };

  const save = async () => {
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
      const saved = await svc.save(values);
      await mutate(saved, { revalidate: false });
      toast.success(Msg.Saved);
    } catch (e) {
      const err = ApiError.from(e);
      if (err.fieldErrors.length > 0) setErrors(Object.fromEntries(err.fieldErrors.map((f) => [f.field, f.message])));
      toast.error(err.message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description}
        actions={canManage && data && (
          <div className="flex gap-2">
            <Button variant="secondary" disabled={!dirty || saving} onClick={() => { setDrafts(draftsOf(data)); setErrors({}); }}>{Msg.Discard}</Button>
            <Button disabled={!dirty || saving} onClick={save}>{Msg.Save}</Button>
          </div>
        )} />
      <CompanyNote />
      {data && !canManage && <p className="mb-4 text-sm text-slate-500">{Msg.ReadOnly}</p>}

      {error ? <ErrorState message={error.message || Msg.LoadFailed} onRetry={() => mutate()} />
        : isLoading || !data ? <Card className="space-y-3 p-5">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-14 w-full" />)}</Card>
        : (
          <div className="space-y-6">
            {data.groups.map((g) => (
              <section key={g.name} aria-labelledby={`group-${g.name}`}>
                <h2 id={`group-${g.name}`} className="mb-2 text-sm font-semibold text-slate-900 dark:text-slate-100">{g.name}</h2>
                <Card className="divide-y divide-slate-100 dark:divide-slate-800">
                  {g.items.map((s) => (
                    <SettingRow key={s.key} setting={s} draft={drafts[s.key] ?? String(s.value)} error={errors[s.key]}
                      canManage={canManage} onChange={(t) => onChange(s.key, t)} />
                  ))}
                </Card>
              </section>
            ))}
          </div>
        )}
    </>
  );
}
