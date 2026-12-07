import { Badge } from '@workora/shared/components/ui/badge';
import { formatDate } from '@workora/shared/lib/utils';
import { formatMoney } from '@/features/payroll/format';
import type { LoanInstalment } from '../types';

/** The instalments of an approved loan, with what payroll has recovered and what closing it early settled. */
export function LoanSchedule({ schedule }: { schedule: LoanInstalment[] }) {
  if (schedule.length === 0) return null;
  return (
    <div className="max-h-72 overflow-auto rounded-lg border border-slate-200 dark:border-slate-800">
      <table className="w-full text-sm">
        <thead className="sticky top-0 bg-slate-50 text-left text-xs text-slate-500 dark:bg-slate-900">
          <tr><th className="px-3 py-2 font-medium">#</th><th className="px-3 py-2 font-medium">Due</th><th className="px-3 py-2 text-right font-medium">Amount</th><th className="px-3 py-2 font-medium">Status</th></tr>
        </thead>
        <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
          {schedule.map((i) => (
            <tr key={i.installmentNumber}>
              <td className="px-3 py-2 tabular-nums text-slate-500">{i.installmentNumber}</td>
              <td className="px-3 py-2">{formatDate(i.dueDate)}</td>
              <td className="px-3 py-2 text-right tabular-nums">{formatMoney(i.amount)}</td>
              <td className="px-3 py-2">{i.isPaid ? <Badge tone="success">Recovered</Badge> : i.settledOn ? <Badge tone="info">Settled</Badge> : <Badge>Due</Badge>}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
