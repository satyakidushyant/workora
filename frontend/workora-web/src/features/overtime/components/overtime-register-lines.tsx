import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Modal } from '@workora/shared/components/ui/modal';
import { formatDate } from '@workora/shared/lib/utils';
import { formatHours } from '@/features/attendance/format';
import { formatMoney } from '@/features/payroll/format';
import { paidInLabel, timeRange } from '../format';
import type { OvertimeRegisterRow } from '../types';

/** An employee's approved overtime in the register's month, request by request. */
export function OvertimeRegisterLines({ row, period, onOpenChange }: {
  row: OvertimeRegisterRow | null; period: string; onOpenChange: (open: boolean) => void;
}) {
  if (!row) return null;
  return (
    <Modal open onOpenChange={onOpenChange} wide title={`${row.employeeName} · ${period}`}
      description={`${row.employeeCode}${row.departmentName ? ` · ${row.departmentName}` : ''}`}
      footer={<Button variant="secondary" onClick={() => onOpenChange(false)}>Close</Button>}>
      <div className="overflow-auto rounded-lg border border-slate-200 dark:border-slate-800">
        <table className="w-full text-sm">
          <thead className="bg-slate-50 text-left text-xs text-slate-500 dark:bg-slate-900">
            <tr>
              <th className="px-3 py-2 font-medium">Date</th><th className="px-3 py-2 font-medium">Time</th>
              <th className="px-3 py-2 text-right font-medium">Hours</th><th className="px-3 py-2 font-medium">Payroll</th>
              <th className="px-3 py-2 text-right font-medium">Amount</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
            {row.lines.map((l) => (
              <tr key={l.id}>
                <td className="px-3 py-2">{formatDate(l.date)}</td>
                <td className="px-3 py-2 tabular-nums">{timeRange(l)}</td>
                <td className="px-3 py-2 text-right tabular-nums">{formatHours(l.hours)}</td>
                <td className="px-3 py-2"><Badge tone={l.payrollRunId ? 'success' : 'warning'}>{paidInLabel(l)}</Badge></td>
                <td className="px-3 py-2 text-right tabular-nums">{l.amount != null ? formatMoney(l.amount) : '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Modal>
  );
}
