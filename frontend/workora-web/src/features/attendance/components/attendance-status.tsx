import { Badge, type BadgeTone } from '@workora/shared/components/ui/badge';
import { AttendanceStatus, CorrectionStatus, type AttendanceStatusCode, type CorrectionStatusCode } from '../types';

const tones: Record<AttendanceStatusCode, BadgeTone> = { 1: 'success', 2: 'warning', 3: 'warning', 4: 'danger', 5: 'info', 6: 'neutral', 7: 'neutral' };

export function AttendanceBadge({ status }: { status: AttendanceStatusCode | null }) {
  if (status == null) return <Badge tone="neutral">Not marked</Badge>;
  return <Badge tone={tones[status] ?? 'neutral'}>{AttendanceStatus[status] ?? 'Unknown'}</Badge>;
}

const correctionTones: Record<CorrectionStatusCode, BadgeTone> = { 1: 'warning', 2: 'success', 3: 'danger', 4: 'info', 5: 'neutral' };

export function CorrectionBadge({ status }: { status: CorrectionStatusCode }) {
  return <Badge tone={correctionTones[status] ?? 'neutral'}>{CorrectionStatus[status] ?? 'Unknown'}</Badge>;
}
