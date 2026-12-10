'use client';

import { useState } from 'react';
import { Input, Select } from '@workora/shared/components/ui/input';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useEmployees } from '../hooks/useEmployees';

/** Pick one current employee of the active company (searchable, 20 results at a time). */
export function EmployeePicker({ id, value, onChange, invalid, onLabel, includeLeft, withoutLogin, initialLabel }: {
  id: string; value: number | null; onChange: (v: number | null) => void; invalid?: boolean;
  /** Also offer people who have left (for statements and history). */
  includeLeft?: boolean;
  /** Offer only people who have no login yet (the chosen one stays). */
  withoutLogin?: boolean;
  /** Text for an already chosen employee who is not in the first results. */
  initialLabel?: string;
  /** Called with the chosen option's text, e.g. "Asha Rao (EMP001)". */
  onLabel?: (label: string | null) => void;
}) {
  const [search, setSearch] = useState('');
  const [chosenLabel, setChosenLabel] = useState<string | null>(initialLabel ?? null);
  const searchTerm = useDebounce(search.trim());
  const { data, isLoading } = useEmployees({ pageNumber: 1, pageSize: 20, searchTerm: searchTerm || undefined });
  // Resigned (4) and terminated (5) employees cannot be scheduled.
  const options = (data?.items ?? []).filter((e) => (includeLeft || e.employmentStatus <= 3) && (!withoutLogin || e.userId == null || e.id === value));
  // Keep the chosen employee visible after the search changes.
  const missing = value != null && !options.some((e) => e.id === value);

  return (
    <div className="space-y-2">
      <Input aria-label="Search employees" placeholder="Search by name or code" value={search} onChange={(e) => setSearch(e.target.value)} />
      <Select
        id={id}
        aria-invalid={invalid}
        value={value ?? ''}
        onChange={(e) => {
          const label = e.target.value ? e.target.selectedOptions[0]?.text ?? null : null;
          setChosenLabel(label);
          onLabel?.(label);
          onChange(e.target.value ? Number(e.target.value) : null);
        }}
      >
        <option value="">{isLoading ? 'Loading…' : options.length ? 'Choose an employee' : 'No employees found'}</option>
        {missing && <option value={value}>{chosenLabel ?? 'Chosen employee'}</option>}
        {options.map((e) => <option key={e.id} value={e.id}>{e.fullName} ({e.employeeCode})</option>)}
      </Select>
    </div>
  );
}
