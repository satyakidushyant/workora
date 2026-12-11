import { LinkTabs } from '@workora/shared/components/ui/link-tabs';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';

export function AttendanceTabs() {
  const canManage = useHasPermission(Permissions.AttendanceManage);
  return (
    <LinkTabs
      label="Attendance pages"
      tabs={[
        { href: '/app/attendance', label: 'Daily register' },
        { href: '/app/attendance/corrections', label: 'Correction requests' },
        ...(canManage ? [{ href: '/app/attendance/devices', label: 'Devices' }, { href: '/app/attendance/qr-points', label: 'QR points' }] : []),
      ]}
    />
  );
}
