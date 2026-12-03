import {
  Building2, CalendarCheck, KeyRound, UserCog, CalendarDays, CreditCard, FileBarChart, LayoutDashboard, Layers, Users, Wallet,
  type LucideIcon,
} from 'lucide-react';
import { ModuleCodes, type ModuleCode } from '@/constants/modules';
import { Permissions } from '@/constants/permissions';

export interface NavItem {
  label: string;
  href: string;
  icon: LucideIcon;
  /** Hidden unless the tenant licenses this module. */
  module?: ModuleCode;
  /** Hidden unless the user has this permission. */
  permission?: string;
  /** Shown but marked as not built yet in the new app. */
  comingSoon?: boolean;
}

export interface NavGroup {
  title: string;
  items: NavItem[];
}

/** Tenant app sidebar (Comprehensive Docs §7.2). Items are filtered by module and permission. */
export const tenantNavigation: NavGroup[] = [
  {
    title: 'Overview',
    items: [{ label: 'Dashboard', href: '/app/dashboard', icon: LayoutDashboard, permission: Permissions.DashboardView }],
  },
  {
    title: 'People',
    items: [
      { label: 'Employees', href: '/app/employees', icon: Users, module: ModuleCodes.Employee, permission: Permissions.EmployeesView },
      { label: 'Attendance', href: '/app/attendance', icon: CalendarCheck, module: ModuleCodes.Attendance, permission: Permissions.AttendanceView, comingSoon: true },
      { label: 'Leave', href: '/app/leave', icon: CalendarDays, module: ModuleCodes.LeaveManagement, permission: Permissions.LeaveView, comingSoon: true },
    ],
  },
  {
    title: 'Finance',
    items: [
      { label: 'Payroll', href: '/app/payroll', icon: Wallet, module: ModuleCodes.Payroll, permission: Permissions.PayrollView, comingSoon: true },
      { label: 'Reports', href: '/app/reports', icon: FileBarChart, module: ModuleCodes.Reports, permission: Permissions.ReportsView, comingSoon: true },
    ],
  },
  {
    title: 'Administration',
    items: [
      { label: 'Organization', href: '/app/organization', icon: Building2, permission: Permissions.BillingView },
      { label: 'Users', href: '/app/users', icon: UserCog, module: ModuleCodes.Users, permission: Permissions.UsersView },
      { label: 'Roles', href: '/app/roles', icon: KeyRound, module: ModuleCodes.Roles, permission: Permissions.RolesView },
    ],
  },
];

/** Platform console sidebar. */
export const platformNavigation: NavGroup[] = [
  {
    title: 'Platform',
    items: [
      { label: 'Dashboard', href: '/platform/dashboard', icon: LayoutDashboard },
      { label: 'Organizations', href: '/platform/organizations', icon: Building2 },
      { label: 'Plans', href: '/platform/plans', icon: Layers },
      { label: 'Billing', href: '/platform/billing', icon: CreditCard, comingSoon: true },
    ],
  },
];
