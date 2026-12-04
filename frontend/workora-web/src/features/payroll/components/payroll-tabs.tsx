import { LinkTabs } from '@workora/shared/components/ui/link-tabs';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';

export function PayrollTabs() {
  const canManage = useHasPermission(Permissions.PayrollManage);
  const tabs = [
    { href: '/app/payroll', label: 'Payroll runs' },
    ...(canManage ? [{ href: '/app/payroll/structures', label: 'Salary structures' }, { href: '/app/payroll/payheads', label: 'Payheads' }] : []),
  ];
  return <LinkTabs label="Payroll pages" tabs={tabs} />;
}
