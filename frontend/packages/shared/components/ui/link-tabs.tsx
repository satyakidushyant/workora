'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { cn } from '../../lib/utils';

/** Page-level tabs that are links; the tab whose href matches the path (exactly, or as a prefix when `prefix`) is current. */
export function LinkTabs({ tabs, label }: { tabs: { href: string; label: string; prefix?: boolean }[]; label: string }) {
  const pathname = usePathname();
  return (
    <nav aria-label={label} className="mb-6 inline-flex max-w-full flex-wrap gap-1 glass-thin rounded-full p-1">
      {tabs.map((t) => {
        const current = t.prefix ? pathname.startsWith(t.href) : pathname === t.href;
        return (
          <Link
            key={t.href}
            href={t.href}
            aria-current={current ? 'page' : undefined}
            className={cn(
              'rounded-full px-4 py-1.5 text-sm transition-colors',
              current
                ? 'bg-brand-600 text-white on-brand shadow-sm'
                : 'text-slate-600 hover:bg-white hover:text-slate-900 dark:text-slate-300 dark:hover:bg-white/10',
            )}
          >
            {t.label}
          </Link>
        );
      })}
    </nav>
  );
}
