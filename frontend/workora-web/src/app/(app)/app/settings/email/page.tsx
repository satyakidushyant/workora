'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { PageHeader } from '@workora/shared/components/ui/card';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { cn } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { EmailLog } from '@/features/emails/components/email-log';
import { SenderPanel } from '@/features/emails/components/sender-panel';
import { TemplatesPanel } from '@/features/emails/components/templates-panel';
import { EmailMessages as Msg } from '@/features/emails/messages';

type Tab = 'sender' | 'wording' | 'sent';
const tabLabels: Record<Tab, string> = { sender: Msg.Sender, wording: Msg.Wording, sent: Msg.Sent };

function EmailSettings() {
  const [tab, setTab] = useState<Tab>('sender');
  return (
    <>
      <Link href="/app/settings" className="mb-2 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700 dark:hover:text-slate-300">
        <ArrowLeft className="h-4 w-4" aria-hidden /> {Msg.Back}
      </Link>
      <PageHeader title={Msg.Title} description={Msg.Description} />
      <CompanyNote />
      <div role="tablist" className="mb-4 inline-flex rounded-md border border-slate-200 p-0.5 dark:border-slate-800">
        {(['sender', 'wording', 'sent'] as const).map((t) => (
          <button key={t} type="button" role="tab" aria-selected={tab === t} onClick={() => setTab(t)}
            className={cn('rounded-full px-3 py-1.5 text-sm font-medium', tab === t ? 'bg-brand-600 text-white on-brand' : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800')}>
            {tabLabels[t]}
          </button>
        ))}
      </div>
      {tab === 'sender' ? <SenderPanel onSent={() => setTab('sent')} /> : tab === 'wording' ? <TemplatesPanel /> : <EmailLog />}
    </>
  );
}

export default function Page() {
  return (
    <RequireModule module={ModuleCodes.Notifications}>
      <RequirePermission permission={Permissions.SettingsManage}><EmailSettings /></RequirePermission>
    </RequireModule>
  );
}
