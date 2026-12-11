'use client';

import { usePathname } from 'next/navigation';
import { useSessionStore } from '../../store/session.store';
import type { NavGroup, NavItem } from './nav-types';

/** Groups with only the items the user's modules and permissions allow; empty groups are dropped. */
export function useVisibleNav(groups: NavGroup[]): NavGroup[] {
  const me = useSessionStore((s) => s.me);
  return groups
    .map((g) => ({
      ...g,
      items: g.items.filter(
        (i) => (!i.module || me?.modules.includes(i.module)) && (!i.permission || me?.permissions.includes(i.permission)),
      ),
    }))
    .filter((g) => g.items.length > 0);
}

/** True for the item whose page is open; the most specific item wins when one href starts another. */
export function useIsActive(all: NavItem[]) {
  const pathname = usePathname();
  const matches = (href: string) => pathname === href || pathname.startsWith(`${href}/`);
  const best = all.filter((i) => !i.comingSoon && matches(i.href)).sort((a, b) => b.href.length - a.href.length)[0];
  return (item: NavItem) => best?.href === item.href;
}
