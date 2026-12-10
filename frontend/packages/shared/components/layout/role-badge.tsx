'use client';

import { cn } from '../../lib/utils';
import { primaryRole } from '../../lib/roles';
import { useSessionStore } from '../../store/session.store';

/** The signed-in user's main role as a coloured badge; other roles show on hover (FR-AC.10). */
export function RoleBadge() {
  const roles = useSessionStore((s) => s.me?.roles ?? []);
  const role = primaryRole(roles);
  if (!role) return null;
  const title = role.others.length > 0 ? `${role.label}, also ${role.others.join(', ')}` : role.label;
  return (
    <span title={title} aria-label={`Role: ${title}`}
      className={cn('hidden items-center whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset sm:inline-flex', role.className)}>
      {role.label}{role.others.length > 0 && <span className="ml-1 opacity-70">+{role.others.length}</span>}
    </span>
  );
}
