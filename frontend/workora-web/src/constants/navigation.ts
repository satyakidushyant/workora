import {
  Megaphone, Building2, BookOpenCheck, ScrollText, CalendarRange, Navigation, Route, BriefcaseBusiness, ClipboardCheck, FileText, GraduationCap, LifeBuoy, MessagesSquare, UserSearch, ListTodo, Target, HandCoins, Hourglass, Laptop, Receipt, ReceiptText, SlidersHorizontal, TrendingUp, DoorOpen, CalendarCheck, CalendarClock, Clock, Sun, UserRound, KeyRound, MapPin, Network, UserCog, CalendarDays, FileBarChart, Landmark, LayoutDashboard, MessageCircleQuestion, ShieldCheck, Users, Wallet, Workflow,
} from 'lucide-react';
import type { NavGroup } from '@workora/shared/components/layout/nav-types';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';

/** Tenant app sidebar (Comprehensive Docs §7.2). Items are filtered by module and permission. */
export const tenantNavigation: NavGroup[] = [
  {
    title: 'Overview',
    items: [{ label: 'Dashboard', href: '/app/dashboard', icon: LayoutDashboard }],
  },
  {
    title: 'My workspace',
    items: [
      { label: 'My day', href: '/app/my/today', icon: Sun },
      { label: 'Ask Workora', href: '/app/assistant', icon: MessageCircleQuestion, module: ModuleCodes.WorkoraAi },
      { label: 'My attendance', href: '/app/my/attendance', icon: CalendarClock, module: ModuleCodes.Attendance, permission: Permissions.AttendanceSelf },
      { label: 'My overtime', href: '/app/my/overtime', icon: Hourglass, module: ModuleCodes.Overtime, permission: Permissions.OvertimeSelf },
      { label: 'My leave', href: '/app/leave/my', icon: CalendarDays, module: ModuleCodes.LeaveManagement, permission: Permissions.LeaveApply },
      { label: 'My payslips', href: '/app/my/payslips', icon: Receipt, module: ModuleCodes.Payroll, permission: Permissions.PayrollSelf },
      { label: 'My tax', href: '/app/my/tax', icon: Landmark, module: ModuleCodes.Compliance, permission: Permissions.PayrollSelf },
      { label: 'My expenses', href: '/app/my/expenses', icon: ReceiptText, module: ModuleCodes.Expenses, permission: Permissions.ExpensesSubmit },
      { label: 'My loans', href: '/app/my/loans', icon: HandCoins, module: ModuleCodes.Loans, permission: Permissions.LoansApply },
      { label: 'My field visits', href: '/app/my/field', icon: Navigation, module: ModuleCodes.FieldTracking, permission: Permissions.FieldTrack },
      { label: 'My assets', href: '/app/my/assets', icon: Laptop, module: ModuleCodes.Assets, permission: Permissions.AssetsSelf },
      { label: 'My tasks', href: '/app/my/tasks', icon: ListTodo, module: ModuleCodes.Tasks, permission: Permissions.TasksView },
      { label: 'My performance', href: '/app/my/performance', icon: Target, module: ModuleCodes.Performance, permission: Permissions.PerformanceSelf },
      { label: 'My tickets', href: '/app/my/helpdesk', icon: LifeBuoy, module: ModuleCodes.Helpdesk, permission: Permissions.HelpdeskView },
      { label: 'My interviews', href: '/app/my/interviews', icon: MessagesSquare, module: ModuleCodes.Recruitment, permission: Permissions.RecruitmentInterview },
      { label: 'My onboarding', href: '/app/my/onboarding', icon: ClipboardCheck, module: ModuleCodes.Onboarding },
      { label: 'My training', href: '/app/my/training', icon: GraduationCap, module: ModuleCodes.Performance },
      { label: 'My documents', href: '/app/my/documents', icon: FileText, module: ModuleCodes.Documents },
      { label: 'Resignation', href: '/app/my/exit', icon: DoorOpen, module: ModuleCodes.Lifecycle, permission: Permissions.ExitsSelf },
      { label: 'Policies', href: '/app/policies', icon: BookOpenCheck, module: ModuleCodes.Policies, permission: Permissions.PoliciesView },
      { label: 'Holidays', href: '/app/holidays', icon: CalendarRange, module: ModuleCodes.Holidays, permission: Permissions.HolidaysView },
      { label: 'My profile', href: '/app/my/profile', icon: UserRound },
    ],
  },
  {
    title: 'People',
    items: [
      { label: 'Employees', href: '/app/employees', icon: Users, module: ModuleCodes.Employee, permission: Permissions.EmployeesView },
      { label: 'Announcements', href: '/app/announcements', icon: Megaphone, permission: Permissions.AnnouncementsManage },
      { label: 'Org chart', href: '/app/org-chart', icon: Workflow, module: ModuleCodes.Employee, permission: Permissions.EmployeesView },
      { label: 'Recruitment', href: '/app/recruitment', icon: UserSearch, module: ModuleCodes.Recruitment, permission: Permissions.RecruitmentView },
      { label: 'Onboarding', href: '/app/onboarding', icon: ClipboardCheck, module: ModuleCodes.Onboarding, permission: Permissions.OnboardingView },
      { label: 'Attendance', href: '/app/attendance', icon: CalendarCheck, module: ModuleCodes.Attendance, permission: Permissions.AttendanceView },
      { label: 'Overtime', href: '/app/overtime', icon: Hourglass, module: ModuleCodes.Overtime, permission: Permissions.OvertimeView },
      { label: 'Salary revisions', href: '/app/salary-revisions', icon: TrendingUp, module: ModuleCodes.SalaryRevision, permission: Permissions.SalaryPropose },
      { label: 'Exits', href: '/app/exits', icon: DoorOpen, module: ModuleCodes.Lifecycle, permission: Permissions.ExitsView },
      { label: 'Shifts', href: '/app/shifts', icon: Clock, module: ModuleCodes.Shifts, permission: Permissions.ShiftsView },
      { label: 'Leave', href: '/app/leave', icon: CalendarDays, module: ModuleCodes.LeaveManagement, permission: Permissions.LeaveView },
      { label: 'Field team', href: '/app/field', icon: Route, module: ModuleCodes.FieldTracking, permission: Permissions.FieldView },
      { label: 'Assets', href: '/app/assets', icon: Laptop, module: ModuleCodes.Assets, permission: Permissions.AssetsView },
      { label: 'Tasks', href: '/app/tasks', icon: ListTodo, module: ModuleCodes.Tasks, permission: Permissions.TasksCreate },
      { label: 'Performance', href: '/app/performance', icon: Target, module: ModuleCodes.Performance, permission: Permissions.PerformanceView },
      { label: 'Training', href: '/app/training', icon: GraduationCap, module: ModuleCodes.Performance, permission: Permissions.TrainingManage },
      { label: 'Documents', href: '/app/documents', icon: FileText, module: ModuleCodes.Documents, permission: Permissions.DocumentsManage },
      { label: 'Helpdesk', href: '/app/helpdesk', icon: LifeBuoy, module: ModuleCodes.Helpdesk, permission: Permissions.HelpdeskManage },
    ],
  },
  {
    title: 'Company setup',
    items: [
      { label: 'Company profile', href: '/app/company', icon: Building2, module: ModuleCodes.Company, permission: Permissions.CompanyView },
      { label: 'Departments', href: '/app/departments', icon: Network, module: ModuleCodes.Departments, permission: Permissions.DepartmentsView },
      { label: 'Designations', href: '/app/designations', icon: BriefcaseBusiness, module: ModuleCodes.Designations, permission: Permissions.DesignationsView },
      { label: 'Branches', href: '/app/branches', icon: MapPin, module: ModuleCodes.Branches, permission: Permissions.BranchesView },
      { label: 'Financial years', href: '/app/financial-years', icon: CalendarRange, module: ModuleCodes.FinancialYear, permission: Permissions.FinancialYearsView },
    ],
  },
  {
    title: 'Finance',
    items: [
      { label: 'Payroll', href: '/app/payroll', icon: Wallet, module: ModuleCodes.Payroll, permission: Permissions.PayrollView },
      { label: 'Overtime register', href: '/app/overtime/register', icon: Hourglass, module: ModuleCodes.Overtime, permission: Permissions.PayrollView },
      { label: 'Expenses', href: '/app/expenses', icon: ReceiptText, module: ModuleCodes.Expenses, permission: Permissions.ExpensesView },
      { label: 'Loans', href: '/app/loans', icon: HandCoins, module: ModuleCodes.Loans, permission: Permissions.LoansView },
      { label: 'Compliance', href: '/app/compliance', icon: ShieldCheck, module: ModuleCodes.Compliance, permission: Permissions.ComplianceView },
      { label: 'Reports', href: '/app/reports', icon: FileBarChart, module: ModuleCodes.Reports, permission: Permissions.ReportsView },
    ],
  },
  {
    title: 'Administration',
    items: [
      { label: 'Organization', href: '/app/organization', icon: Building2, permission: Permissions.BillingView },
      { label: 'Users', href: '/app/users', icon: UserCog, module: ModuleCodes.Users, permission: Permissions.UsersView },
      { label: 'Roles', href: '/app/roles', icon: KeyRound, module: ModuleCodes.Roles, permission: Permissions.RolesView },
      { label: 'Audit log', href: '/app/audit', icon: ScrollText, permission: Permissions.AuditView },
      { label: 'Settings', href: '/app/settings', icon: SlidersHorizontal, permission: Permissions.SettingsView },
    ],
  },
];
