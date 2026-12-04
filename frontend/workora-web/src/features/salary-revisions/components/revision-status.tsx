import { Badge } from '@workora/shared/components/ui/badge';
import { revisionTone } from '../format';
import { SalaryRevisionStatusLabels } from '../messages';
import type { SalaryRevisionStatusCode } from '../types';

export function RevisionStatusBadge({ status }: { status: SalaryRevisionStatusCode }) {
  return <Badge tone={revisionTone(status)}>{SalaryRevisionStatusLabels[status]}</Badge>;
}
