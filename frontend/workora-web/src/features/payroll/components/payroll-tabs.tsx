import { LinkTabs } from '@workora/shared/components/ui/link-tabs';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { PayrollApprovalMessages } from '@/features/payroll-approvals/messages';
import { ConsolidatedPayrollMessages } from '@/features/payroll-consolidated/messages';

export function PayrollTabs() {
  const canManage = useHasPermission(Permissions.PayrollManage);
  const canApprove = useHasPermission(Permissions.PayrollApprove);
  const canSettings = useHasPermission(Permissions.SettingsManage);
  const tabs = [
    { href: '/app/payroll', label: 'Payroll runs' },
    ...(canManage ? [{ href: '/app/payroll/structures', label: 'Salary structures' }, { href: '/app/payroll/payheads', label: 'Payheads' }] : []),
    ...(canManage || canApprove || canSettings ? [{ href: '/app/payroll/approvals', label: PayrollApprovalMessages.Tab }] : []),
    { href: '/app/payroll/consolidated', label: ConsolidatedPayrollMessages.Tab },
  ];
  return <LinkTabs label="Payroll pages" tabs={tabs} />;
}
