import { Badge } from '@workora/shared/components/ui/badge';
import { loanTone } from '../format';
import { LoanStatus, type LoanStatusCode } from '../types';

export function LoanStatusBadge({ status }: { status: LoanStatusCode }) {
  return <Badge tone={loanTone(status)}>{LoanStatus[status]}</Badge>;
}
