'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { PageHeader } from '@workora/shared/components/ui/card';
import { Permissions } from '@workora/shared/constants/permissions';
import { cn } from '@workora/shared/lib/utils';
import { AttendanceTabs } from '@/features/attendance/components/attendance-tabs';
import { DeviceList } from '@/features/attendance-devices/components/device-list';
import { PunchLog } from '@/features/attendance-devices/components/punch-log';
import { PunchUpload } from '@/features/attendance-devices/components/punch-upload';
import { DeviceMessages as Msg } from '@/features/attendance-devices/messages';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';

type Tab = 'devices' | 'punches' | 'upload';
const tabLabels: Record<Tab, string> = { devices: Msg.TabDevices, punches: Msg.TabPunches, upload: Msg.TabUpload };

function Devices() {
  const [tab, setTab] = useState<Tab>('devices');
  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description} />
      <AttendanceTabs />
      <CompanyNote />
      <div role="tablist" className="mb-4 inline-flex rounded-md border border-slate-200 p-0.5 dark:border-slate-800">
        {(['devices', 'punches', 'upload'] as const).map((t) => (
          <button key={t} type="button" role="tab" aria-selected={tab === t} onClick={() => setTab(t)}
            className={cn('rounded-full px-3 py-1.5 text-sm font-medium', tab === t ? 'bg-brand-600 text-white on-brand' : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800')}>
            {tabLabels[t]}
          </button>
        ))}
      </div>
      {tab === 'devices' ? <DeviceList /> : tab === 'punches' ? <PunchLog /> : <PunchUpload />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.AttendanceManage}><Devices /></RequirePermission>;
}
