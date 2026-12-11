'use client';

import * as Menu from '@radix-ui/react-dropdown-menu';
import { LogOut, MonitorSmartphone, Moon, Sun } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { signOut } from '../../lib/axios';
import { roleLabel } from '../../lib/roles';
import { initials } from '../../lib/utils';
import { useSessionStore } from '../../store/session.store';
import { useUiStore } from '../../store/ui.store';

/** The account menu; `sessionsHref` adds a link to the user's signed-in devices (FR-03.6). */
export function UserMenu({ sessionsHref }: { sessionsHref?: string }) {
  const router = useRouter();
  const me = useSessionStore((s) => s.me);
  const { theme, toggleTheme } = useUiStore();
  if (!me) return null;

  const item = 'flex cursor-pointer items-center gap-2 rounded-2xl px-3 py-2 text-sm text-slate-700 outline-none data-[highlighted]:bg-brand-100 dark:text-slate-200 dark:data-[highlighted]:bg-white/10';

  return (
    <Menu.Root>
      <Menu.Trigger aria-label="Account menu" className="flex h-10 w-10 items-center justify-center glass-thin rounded-full text-sm font-medium text-slate-800 hover:bg-white/80 dark:text-slate-100">
        {initials(me.firstName, me.lastName)}
      </Menu.Trigger>
      <Menu.Portal>
        <Menu.Content align="end" sideOffset={6} className="z-50 min-w-60 glass-thick rounded-3xl p-2">
          <div className="px-2 py-2">
            <p className="text-sm font-medium text-slate-900 dark:text-slate-100">{me.firstName} {me.lastName}</p>
            <p className="truncate text-xs text-slate-500">{me.email}</p>
            <p className="mt-1 text-xs text-slate-400">{me.roles.map(roleLabel).join(', ')}</p>
          </div>
          <Menu.Separator className="my-1 h-px bg-slate-200 dark:bg-slate-700" />
          <Menu.Item className={item} onSelect={toggleTheme}>
            {theme === 'dark' ? <Sun className="h-4 w-4" /> : <Moon className="h-4 w-4" />}
            {theme === 'dark' ? 'Light theme' : 'Dark theme'}
          </Menu.Item>
          {sessionsHref && (
            <Menu.Item className={item} onSelect={() => router.push(sessionsHref)}>
              <MonitorSmartphone className="h-4 w-4" /> Signed-in devices
            </Menu.Item>
          )}
          <Menu.Item className={item} onSelect={() => void signOut()}>
            <LogOut className="h-4 w-4" /> Sign out
          </Menu.Item>
        </Menu.Content>
      </Menu.Portal>
    </Menu.Root>
  );
}
