'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { cn } from '../../lib/utils';

/** Page-level tabs that are links; the tab whose href matches the path (exactly, or as a prefix when `prefix`) is current. */
export function LinkTabs({ tabs, label }: { tabs: { href: string; label: string; prefix?: boolean }[]; label: string }) {
  const pathname = usePathname();
  return (
    <nav aria-label={label} className="mb-6 flex gap-1 border-b border-slate-200 dark:border-slate-800">
      {tabs.map((t) => {
        const current = t.prefix ? pathname.startsWith(t.href) : pathname === t.href;
        return (
          <Link
            key={t.href}
            href={t.href}
            aria-current={current ? 'page' : undefined}
            className={cn(
              '-mb-px border-b-2 px-3 py-2 text-sm font-medium',
              current
                ? 'border-brand-600 text-brand-700 dark:text-brand-300'
                : 'border-transparent text-slate-500 hover:border-slate-300 hover:text-slate-700 dark:hover:text-slate-300',
            )}
          >
            {t.label}
          </Link>
        );
      })}
    </nav>
  );
}
