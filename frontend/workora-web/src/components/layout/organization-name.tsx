'use client';

import { useSessionStore } from '@workora/shared/store/session.store';

/** The organization's name in the top bar, before the company (FR-AC.10). */
export function OrganizationName() {
  const name = useSessionStore((s) => s.me?.tenant?.name);
  if (!name) return null;
  return (
    <span className="hidden max-w-48 items-center gap-2 truncate text-sm font-semibold text-slate-900 dark:text-slate-100 md:flex">
      <span className="truncate" title={name}>{name}</span>
      <span aria-hidden className="text-slate-300 dark:text-slate-600">/</span>
    </span>
  );
}
