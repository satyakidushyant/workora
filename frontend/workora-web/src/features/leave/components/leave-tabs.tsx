import { LinkTabs } from '@workora/shared/components/ui/link-tabs';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';

export function LeaveTabs() {
  const canView = useHasPermission(Permissions.LeaveView);
  const canApply = useHasPermission(Permissions.LeaveApply);
  const tabs = [
    ...(canView ? [{ href: '/app/leave', label: 'Requests' }] : []),
    ...(canApply ? [{ href: '/app/leave/my', label: 'My leave' }, { href: '/app/leave/encashments', label: 'Encashment' }] : []),
    ...(canView
      ? [
          { href: '/app/leave/calendar', label: 'Calendar' },
          { href: '/app/leave/balances', label: 'Balances' },
          { href: '/app/leave/types', label: 'Leave types' },
        ]
      : []),
  ];
  return <LinkTabs label="Leave pages" tabs={tabs} />;
}
