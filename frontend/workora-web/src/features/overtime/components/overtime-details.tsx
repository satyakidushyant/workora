import { DefinitionList } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { formatDate } from '@workora/shared/lib/utils';
import { formatHours } from '@/features/attendance/format';
import { formatMoney } from '@/features/payroll/format';
import { overtimeStage, timeRange } from '../format';
import type { OvertimeRequest } from '../types';

export function OvertimeDetails({ request: o }: { request: OvertimeRequest }) {
  return (
    <div className="space-y-4">
      <DefinitionList items={[
        { label: 'Date', value: formatDate(o.overtimeDate) },
        { label: 'Time', value: timeRange(o) },
        { label: 'Hours', value: formatHours(o.hours) },
        { label: 'Asked', value: formatDate(o.createdAt) },
        { label: 'For', value: o.reason },
        { label: 'Where it is', value: overtimeStage(o) },
        ...(o.paidAmount != null ? [{ label: 'Paid', value: <span className="tabular-nums">{formatMoney(o.paidAmount)}</span> }] : []),
      ]} />
      {o.reviewComments && (
        <Alert tone={o.status === 4 ? 'danger' : 'info'} title={o.status === 4 ? 'Rejected' : 'Reviewer comment'}>{o.reviewComments}</Alert>
      )}
    </div>
  );
}
