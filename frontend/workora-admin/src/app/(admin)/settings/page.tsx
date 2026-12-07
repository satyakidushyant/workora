'use client';

import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { SettingGroups, useSettingsEditor } from '@workora/shared/components/settings/settings-editor';
import { SettingMessages } from '@workora/shared/constants/messages';
import { usePlatformSettings } from '@/features/platform/hooks/usePlatform';
import { PlatformMessages as Msg } from '@/features/platform/messages';
import { platformService } from '@/features/platform/services/platform.service';

const labels = { usual: Msg.BuiltIn, reset: Msg.UseBuiltIn };

export default function PlatformSettingsPage() {
  const { data, error, isLoading, mutate } = usePlatformSettings();
  const ed = useSettingsEditor(data, platformService.saveSettings, (saved) => mutate(saved, { revalidate: false }), Msg.SettingsSaved);

  return (
    <>
      <PageHeader title={Msg.SettingsTitle} description={Msg.SettingsDescription}
        actions={data && (
          <div className="flex gap-2">
            <Button variant="secondary" disabled={!ed.dirty || ed.saving} onClick={ed.discard}>{SettingMessages.Discard}</Button>
            <Button disabled={!ed.dirty || ed.saving} onClick={ed.submit}>{SettingMessages.Save}</Button>
          </div>
        )} />
      {error ? <ErrorState message={error.message || SettingMessages.LoadFailed} onRetry={() => mutate()} />
        : isLoading || !data ? <Card className="space-y-3 p-5">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-14 w-full" />)}</Card>
        : <SettingGroups data={data} drafts={ed.drafts} errors={ed.errors} onChange={ed.onChange} labels={labels} />}
    </>
  );
}
