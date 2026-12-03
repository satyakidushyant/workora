import { LinkTabs } from '@workora/shared/components/ui/link-tabs';

export function AttendanceTabs() {
  return (
    <LinkTabs
      label="Attendance pages"
      tabs={[
        { href: '/app/attendance', label: 'Daily register' },
        { href: '/app/attendance/corrections', label: 'Correction requests' },
      ]}
    />
  );
}
