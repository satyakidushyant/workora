'use client';

import { Select } from '@workora/shared/components/ui/input';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { HolidayMessages as Msg } from '../messages';

/** Branch picker: '' is everyone (or every branch when filtering). Loads branches only where it is shown. */
export function BranchSelect({ id, value, onChange, allLabel = Msg.EveryBranch, ...rest }: {
  id?: string; value: number | null; onChange: (v: number | null) => void; allLabel?: string; 'aria-label'?: string;
}) {
  const { data: branches } = useLookup('branches');
  return (
    <Select id={id} value={value ?? ''} onChange={(e) => onChange(e.target.value ? Number(e.target.value) : null)} {...rest}>
      <option value="">{allLabel}</option>
      {(branches ?? []).map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
    </Select>
  );
}
