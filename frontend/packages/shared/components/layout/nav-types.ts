import type { LucideIcon } from 'lucide-react';

export interface NavItem {
  label: string;
  href: string;
  icon: LucideIcon;
  /** Hidden unless the tenant licenses this module. */
  module?: string;
  /** Hidden unless the user has this permission. */
  permission?: string;
  /** Shown but marked as not built yet. */
  comingSoon?: boolean;
}

export interface NavGroup {
  title: string;
  items: NavItem[];
}
