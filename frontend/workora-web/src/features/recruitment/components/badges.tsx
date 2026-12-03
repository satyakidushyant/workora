import { Badge } from '@workora/shared/components/ui/badge';
import { jobTone, offerTone, resultTone, stageTone } from '../format';
import {
  CandidateStage, InterviewResult, JobStatus, OfferStatus,
  type CandidateStageCode, type InterviewResultCode, type JobStatusCode, type OfferStatusCode,
} from '../types';

export function JobStatusBadge({ status }: { status: JobStatusCode }) {
  return <Badge tone={jobTone(status)}>{JobStatus[status]}</Badge>;
}

export function StageBadge({ stage }: { stage: CandidateStageCode }) {
  return <Badge tone={stageTone(stage)}>{CandidateStage[stage]}</Badge>;
}

export function OfferStatusBadge({ status }: { status: OfferStatusCode }) {
  return <Badge tone={offerTone(status)}>{OfferStatus[status]}</Badge>;
}

export function ResultBadge({ result }: { result: InterviewResultCode }) {
  return <Badge tone={resultTone(result)}>{InterviewResult[result]}</Badge>;
}

/** "★★★★☆" with a label for screen readers. */
export function Stars({ rating }: { rating: number }) {
  return (
    <span className="text-amber-500" aria-label={`${rating} out of 5`} title={`${rating} out of 5`}>
      {'★'.repeat(rating)}<span className="text-slate-300 dark:text-slate-600">{'★'.repeat(5 - rating)}</span>
    </span>
  );
}
