'use client';

import { Search, X } from 'lucide-react';
import { useState } from 'react';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Input } from '@workora/shared/components/ui/input';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useOrganizations } from '@/features/platform/hooks/usePlatform';
import { BroadcastMessages as Msg } from '../messages';
import type { ChosenOrganization } from '../types';

/** Search organizations and tick the ones a notice goes to; the chosen ones stay listed above the search. */
export function OrganizationPicker({ chosen, onChange }: { chosen: ChosenOrganization[]; onChange: (v: ChosenOrganization[]) => void }) {
  const [search, setSearch] = useState('');
  const searchTerm = useDebounce(search.trim());
  const { data, isLoading } = useOrganizations({ pageNumber: 1, pageSize: 10, searchTerm: searchTerm || undefined });
  const has = (uuid: string) => chosen.some((c) => c.uuid === uuid);
  const toggle = (o: ChosenOrganization) => onChange(has(o.uuid) ? chosen.filter((c) => c.uuid !== o.uuid) : [...chosen, o]);

  return (
    <div className="space-y-3 rounded-md border border-slate-200 p-3 dark:border-slate-800">
      {chosen.length > 0 && (
        <div>
          <p className="mb-2 text-xs font-medium text-slate-500">{Msg.Chosen(chosen.length)}</p>
          <ul className="flex flex-wrap gap-2">
            {chosen.map((c) => (
              <li key={c.uuid} className="inline-flex items-center gap-1 rounded-md bg-brand-50 px-2 py-1 text-xs text-brand-700 dark:bg-brand-950 dark:text-brand-300">
                {c.name}
                <button type="button" aria-label={Msg.Remove(c.name)} onClick={() => toggle(c)} className="rounded hover:bg-brand-100 dark:hover:bg-brand-900">
                  <X className="h-3 w-3" aria-hidden />
                </button>
              </li>
            ))}
          </ul>
        </div>
      )}
      <div className="relative">
        <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" aria-hidden />
        <Input aria-label={Msg.SearchOrganizations} placeholder={Msg.SearchPlaceholder} className="pl-9" value={search} onChange={(e) => setSearch(e.target.value)} />
      </div>
      <ul className="max-h-56 space-y-1 overflow-y-auto">
        {isLoading && !data ? <li className="text-sm text-slate-500">…</li>
          : (data?.items ?? []).length === 0 ? <li className="text-sm text-slate-500">{Msg.NoMatches}</li>
          : data!.items.map((o) => (
            <li key={o.tenantUuid}>
              <Checkbox checked={has(o.tenantUuid)} onChange={() => toggle({ uuid: o.tenantUuid, name: o.name, code: o.code })}
                label={<span>{o.name} <span className="text-xs text-slate-500">{o.code}{o.status ? ` · ${o.status}` : ''}</span></span>} />
            </li>
          ))}
      </ul>
    </div>
  );
}
