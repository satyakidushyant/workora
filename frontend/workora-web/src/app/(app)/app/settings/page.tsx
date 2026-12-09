'use client';

import { Mail, MessageSquareText } from 'lucide-react';
import Link from 'next/link';
import { HasModule } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { SettingGroups, useSettingsEditor } from '@workora/shared/components/settings/settings-editor';
import { SettingMessages } from '@workora/shared/constants/messages';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { EmailMessages } from '@/features/emails/messages';
import { SmsMessages } from '@/features/text-messages/messages';
import { useCompanySettings } from '@/features/settings/hooks/useCompanySettings';
import { CompanySettingMessages as Msg } from '@/features/settings/messages';
import { settingsService as svc } from '@/features/settings/services/settings.service';

export default function SettingsPage() {
  const { data, error, isLoading, mutate } = useCompanySettings();
  const ed = useSettingsEditor(data, svc.save, (saved) => mutate(saved, { revalidate: false }), Msg.Saved);
  const canManage = data?.canManage ?? false;

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description}
        actions={canManage && data && (
          <div className="flex gap-2">
            <HasModule module={ModuleCodes.Notifications}>
              <Button variant="ghost" asChild><Link href="/app/settings/email"><Mail className="h-4 w-4" aria-hidden /> {EmailMessages.OpenEmail}</Link></Button>
              <Button variant="ghost" asChild><Link href="/app/settings/text-messages"><MessageSquareText className="h-4 w-4" aria-hidden /> {SmsMessages.OpenTexts}</Link></Button>
            </HasModule>
            <Button variant="secondary" disabled={!ed.dirty || ed.saving} onClick={ed.discard}>{SettingMessages.Discard}</Button>
            <Button disabled={!ed.dirty || ed.saving} onClick={ed.submit}>{SettingMessages.Save}</Button>
          </div>
        )} />
      <CompanyNote />
      {data && !canManage && <p className="mb-4 text-sm text-slate-500">{Msg.ReadOnly}</p>}

      {error ? <ErrorState message={error.message || SettingMessages.LoadFailed} onRetry={() => mutate()} />
        : isLoading || !data ? <Card className="space-y-3 p-5">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-14 w-full" />)}</Card>
        : <SettingGroups data={data} drafts={ed.drafts} errors={ed.errors} onChange={ed.onChange} />}
    </>
  );
}
