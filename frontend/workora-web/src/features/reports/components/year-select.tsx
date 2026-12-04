import { Field, Select } from '@workora/shared/components/ui/input';
import { recentYears } from '../format';

export function YearSelect({ value, onChange }: { value: number; onChange: (year: number) => void }) {
  return (
    <Field label="Year" htmlFor="rep-year">
      <Select id="rep-year" className="w-32" value={value} onChange={(e) => onChange(Number(e.target.value))}>
        {recentYears().map((y) => <option key={y} value={y}>{y}</option>)}
      </Select>
    </Field>
  );
}
