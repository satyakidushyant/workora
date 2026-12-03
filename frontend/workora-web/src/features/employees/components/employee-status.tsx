import { Badge, type BadgeTone } from '@workora/shared/components/ui/badge';
import { EmploymentStatus, type Employee } from '../types';

const tones: Record<keyof typeof EmploymentStatus, BadgeTone> = { 1: 'success', 2: 'info', 3: 'warning', 4: 'neutral', 5: 'danger' };

export function EmployeeStatusBadge({ status }: { status: Employee['employmentStatus'] }) {
  return <Badge tone={tones[status] ?? 'neutral'}>{EmploymentStatus[status] ?? 'Unknown'}</Badge>;
}
