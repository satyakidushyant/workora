import { Badge } from '@workora/shared/components/ui/badge';
import { payrollTone } from '../format';
import { PayrollStatus, type PayrollStatusCode } from '../types';

export function PayrollStatusBadge({ status }: { status: PayrollStatusCode }) {
  return <Badge tone={payrollTone(status)}>{PayrollStatus[status] ?? 'Unknown'}</Badge>;
}
