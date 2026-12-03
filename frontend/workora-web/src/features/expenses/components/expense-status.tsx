import { Badge } from '@workora/shared/components/ui/badge';
import { expenseTone } from '../format';
import { ExpenseStatus, type ExpenseStatusCode } from '../types';

export function ExpenseStatusBadge({ status }: { status: ExpenseStatusCode }) {
  return <Badge tone={expenseTone(status)}>{ExpenseStatus[status]}</Badge>;
}
