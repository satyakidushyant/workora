import { Badge } from '@workora/shared/components/ui/badge';
import { assetTone, repairState } from '../format';
import { AssetStatus, type AssetRepair, type AssetStatusCode } from '../types';

export function AssetStatusBadge({ status }: { status: AssetStatusCode }) {
  return <Badge tone={assetTone(status)}>{AssetStatus[status]}</Badge>;
}

export function RepairStateBadge({ repair }: { repair: Pick<AssetRepair, 'returnedDate' | 'outcome'> }) {
  const s = repairState(repair);
  return <Badge tone={s.tone}>{s.label}</Badge>;
}
