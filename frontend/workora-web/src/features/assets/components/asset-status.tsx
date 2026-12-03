import { Badge } from '@workora/shared/components/ui/badge';
import { assetTone } from '../format';
import { AssetStatus, type AssetStatusCode } from '../types';

export function AssetStatusBadge({ status }: { status: AssetStatusCode }) {
  return <Badge tone={assetTone(status)}>{AssetStatus[status]}</Badge>;
}
