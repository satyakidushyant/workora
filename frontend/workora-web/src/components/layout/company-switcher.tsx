'use client';

import * as Menu from '@radix-ui/react-dropdown-menu';
import { Building, Check, ChevronsUpDown } from 'lucide-react';
import { useState } from 'react';
import { Spinner } from '@workora/shared/components/ui/feedback';
import { switchCompany } from '@/services/company';
import { useSessionStore } from '@workora/shared/store/session.store';
import { toast } from '@workora/shared/store/toast.store';
import { OrganizationMessages } from '@/features/organization/messages';

/** Top-bar company switcher (Comprehensive Docs §6.2). Hidden when the user has one company. */
export function CompanySwitcher() {
  const me = useSessionStore((s) => s.me);
  const [busy, setBusy] = useState(false);
  if (!me?.activeCompany) return null;

  const onSwitch = async (uuid: string, name: string) => {
    if (uuid === me.activeCompany?.uuid) return;
    setBusy(true);
    try {
      await switchCompany(uuid);
      toast.success(OrganizationMessages.SwitchedTo(name));
    } catch {
      toast.error(OrganizationMessages.CouldNotSwitchCompany, OrganizationMessages.YouMayNoLongerHave);
    } finally {
      setBusy(false);
    }
  };

  const label = (
    <span className="flex min-w-0 items-center gap-2">
      <Building className="h-4 w-4 shrink-0 text-slate-400" />
      <span className="truncate">{me.activeCompany.name}</span>
    </span>
  );

  if (me.companies.length <= 1) {
    return <div className="hidden max-w-56 items-center px-3 text-sm font-medium text-slate-700 dark:text-slate-200 sm:flex">{label}</div>;
  }

  return (
    <Menu.Root>
      <Menu.Trigger
        disabled={busy}
        aria-label="Switch company"
        className="flex h-9 max-w-64 items-center gap-2 rounded-lg border border-slate-200 px-3 text-sm font-medium text-slate-700 hover:bg-slate-50 dark:border-slate-700 dark:text-slate-200 dark:hover:bg-slate-900"
      >
        {label}
        {busy ? <Spinner className="h-4 w-4" /> : <ChevronsUpDown className="h-4 w-4 shrink-0 text-slate-400" />}
      </Menu.Trigger>
      <Menu.Portal>
        <Menu.Content align="start" sideOffset={6} className="z-50 min-w-64 rounded-lg border border-slate-200 bg-white p-1 shadow-lg dark:border-slate-700 dark:bg-slate-900">
          <Menu.Label className="px-2 py-1.5 text-xs text-slate-500">Companies in {me.tenant?.name}</Menu.Label>
          {me.companies.map((c) => (
            <Menu.Item
              key={c.uuid}
              onSelect={() => onSwitch(c.uuid, c.name)}
              className="flex cursor-pointer items-center gap-2 rounded-md px-2 py-2 text-sm text-slate-700 outline-none data-[highlighted]:bg-slate-100 dark:text-slate-200 dark:data-[highlighted]:bg-slate-800"
            >
              <span className="flex-1 truncate">{c.name}</span>
              <span className="text-xs text-slate-400">{c.code}</span>
              {c.uuid === me.activeCompany?.uuid && <Check className="h-4 w-4 text-brand-600" />}
            </Menu.Item>
          ))}
        </Menu.Content>
      </Menu.Portal>
    </Menu.Root>
  );
}
