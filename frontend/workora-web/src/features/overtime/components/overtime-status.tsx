import { Badge } from '@workora/shared/components/ui/badge';
import { overtimeTone } from '../format';
import { OvertimeStatus, type OvertimeStatusCode } from '../types';

export function OvertimeStatusBadge({ status }: { status: OvertimeStatusCode }) {
  return <Badge tone={overtimeTone(status)}>{OvertimeStatus[status] ?? 'Pending'}</Badge>;
}
