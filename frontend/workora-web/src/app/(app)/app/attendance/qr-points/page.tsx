'use client';

import { RequirePermission } from '@workora/shared/components/access/access';
import { PageHeader } from '@workora/shared/components/ui/card';
import { Permissions } from '@workora/shared/constants/permissions';
import { AttendanceTabs } from '@/features/attendance/components/attendance-tabs';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { QrPointList } from '@/features/qr-points/components/qr-point-list';

export default function Page() {
  return (
    <RequirePermission permission={Permissions.AttendanceManage}>
      <PageHeader title="Attendance" description="Daily register, corrections and how punches reach Workora." />
      <AttendanceTabs />
      <CompanyNote />
      <QrPointList />
    </RequirePermission>
  );
}
