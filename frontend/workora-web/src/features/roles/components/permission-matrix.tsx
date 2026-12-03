'use client';

import { Search } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Input } from '@workora/shared/components/ui/input';
import type { ModulePermissions } from '../types';

/** Permission checkboxes grouped by module, with a per-module "all" toggle and a search box. */
export function PermissionMatrix({ catalog, selected, onChange, readOnly }: {
  catalog: ModulePermissions[]; selected: Set<number>; onChange: (next: Set<number>) => void; readOnly?: boolean;
}) {
  const [query, setQuery] = useState('');
  const q = query.trim().toLowerCase();
  const groups = useMemo(
    () => catalog
      .map((g) => ({ ...g, permissions: g.permissions.filter((p) => !q || `${p.name} ${p.code} ${g.module}`.toLowerCase().includes(q)) }))
      .filter((g) => g.permissions.length > 0),
    [catalog, q],
  );

  const set = (ids: number[], on: boolean) => {
    const next = new Set(selected);
    for (const id of ids) { if (on) next.add(id); else next.delete(id); }
    onChange(next);
  };

  return (
    <div>
      <div className="relative mb-4 max-w-sm">
        <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
        <Input aria-label="Search permissions" placeholder="Search permissions" className="pl-9" value={query} onChange={(e) => setQuery(e.target.value)} />
      </div>
      {groups.length === 0 && <p className="text-sm text-slate-500">No permissions match.</p>}
      <div className="grid gap-4 md:grid-cols-2">
        {groups.map((g) => {
          const ids = g.permissions.map((p) => p.id);
          const count = ids.filter((id) => selected.has(id)).length;
          const all = count === ids.length;
          return (
            <fieldset key={g.module} className="rounded-lg border border-slate-200 p-4 dark:border-slate-800">
              <legend className="sr-only">{g.module}</legend>
              <div className="mb-3 flex items-center justify-between gap-2">
                <p className="font-medium capitalize text-slate-900 dark:text-slate-100">{g.module}</p>
                <div className="flex items-center gap-3 text-xs text-slate-500">
                  <span>{count}/{ids.length}</span>
                  {!readOnly && (
                    <button type="button" className="font-medium text-brand-600 hover:underline" onClick={() => set(ids, !all)}>
                      {all ? 'Clear' : 'Select all'}
                    </button>
                  )}
                </div>
              </div>
              <div className="space-y-2">
                {g.permissions.map((p) => (
                  <Checkbox
                    key={p.id}
                    id={`perm-${p.id}`}
                    type="checkbox"
                    checked={selected.has(p.id)}
                    disabled={readOnly}
                    onChange={(e) => set([p.id], e.target.checked)}
                    label={p.name}
                    hint={<code>{p.code}</code>}
                  />
                ))}
              </div>
            </fieldset>
          );
        })}
      </div>
    </div>
  );
}
