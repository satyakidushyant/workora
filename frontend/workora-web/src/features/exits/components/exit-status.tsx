import { Badge } from '@workora/shared/components/ui/badge';
import { exitTone } from '../format';
import { ExitStatusLabels } from '../messages';
import type { ExitStatusCode } from '../types';

export function ExitStatusBadge({ status }: { status: ExitStatusCode }) {
  return <Badge tone={exitTone(status)}>{ExitStatusLabels[status]}</Badge>;
}
