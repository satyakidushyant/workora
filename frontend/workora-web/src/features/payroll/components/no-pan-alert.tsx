import Link from 'next/link';
import { Alert } from '@workora/shared/components/ui/feedback';
import { formatMoney } from '../format';
import { PayrollMessages } from '../messages';
import type { NoPanTax } from '../types';

/** Before a run is approved: who is taxed at 20% for want of a PAN, and how much. Nothing when nobody is. */
export function NoPanAlert({ people, canOpen }: { people: NoPanTax[] | undefined; canOpen: boolean }) {
  if (!people?.length) return null;
  return (
    <Alert tone="warning" title={PayrollMessages.NoPanTitle(people.length)}>
      <p>{PayrollMessages.NoPanHelp}</p>
      <ul className="mt-2 max-h-48 space-y-1 overflow-y-auto pr-2">
        {people.map((p) => (
          <li key={p.employeeId} className="flex flex-wrap items-baseline justify-between gap-x-4">
            <span>
              {canOpen ? <Link href={`/app/employees/${p.employeeId}`} className="font-medium underline underline-offset-2">{p.employeeName}</Link> : <span className="font-medium">{p.employeeName}</span>}
              {' '}({p.employeeCode}){p.panAdded && <strong> · {PayrollMessages.NoPanAdded}</strong>}
            </span>
            <span className="tabular-nums">{formatMoney(p.tax)}</span>
          </li>
        ))}
      </ul>
    </Alert>
  );
}
