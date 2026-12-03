import { Badge } from '@workora/shared/components/ui/badge';
import { declarationTone } from '../format';
import { DeclarationStatus, type DeclarationStatusCode } from '../types';

export function DeclarationStatusBadge({ status }: { status: DeclarationStatusCode }) {
  return <Badge tone={declarationTone(status)}>{DeclarationStatus[status]}</Badge>;
}
