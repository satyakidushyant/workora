import { Building2, CreditCard, LayoutDashboard, Layers, Megaphone, SlidersHorizontal, UserCog } from 'lucide-react';
import type { NavGroup } from '@workora/shared/components/layout/nav-types';

/** Admin panel sidebar. */
export const adminNavigation: NavGroup[] = [
  {
    title: 'Platform',
    items: [
      { label: 'Dashboard', href: '/dashboard', icon: LayoutDashboard },
      { label: 'Organizations', href: '/organizations', icon: Building2 },
      { label: 'Plans', href: '/plans', icon: Layers },
      { label: 'Broadcasts', href: '/broadcasts', icon: Megaphone },
      { label: 'Settings', href: '/settings', icon: SlidersHorizontal },
      { label: 'Staff', href: '/users', icon: UserCog, permission: 'superadmin.users' },
      { label: 'Billing', href: '/billing', icon: CreditCard, comingSoon: true },
    ],
  },
];
