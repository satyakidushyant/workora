'use client';

import { useState } from 'react';
import { Input, Select } from '@workora/shared/components/ui/input';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useEmployees } from '../hooks/useEmployees';

/** Pick a reporting manager from the active company's employees (searchable, 20 results at a time). */
export function ManagerSelect({ id, value, onChange, excludeId, currentName }: {
  id: string; value: number | null; onChange: (v: number | null) => void; excludeId?: number; currentName?: string | null;
}) {
  const [search, setSearch] = useState('');
  const searchTerm = useDebounce(search.trim());
  const { data } = useEmployees({ pageNumber: 1, pageSize: 20, searchTerm: searchTerm || undefined });
  const options = (data?.items ?? []).filter((e) => e.id !== excludeId && e.isActive);
  const missing = value != null && !options.some((e) => e.id === value);

  return (
    <div className="space-y-2">
      <Input aria-label="Search managers" placeholder="Search by name or code" value={search} onChange={(e) => setSearch(e.target.value)} />
      <Select id={id} value={value ?? ''} onChange={(e) => onChange(e.target.value ? Number(e.target.value) : null)}>
        <option value="">No manager</option>
        {missing && <option value={value}>{currentName ?? `Current manager`}</option>}
        {options.map((e) => <option key={e.id} value={e.id}>{e.fullName} ({e.employeeCode})</option>)}
      </Select>
    </div>
  );
}
