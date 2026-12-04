import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { PolicyMessages } from './messages';
import type { PolicyStatusCode } from './types';

/** Files a policy version may have (PolicyLimits.FileTypes on the API). */
export const POLICY_EXTENSIONS = ['.pdf', '.doc', '.docx'] as const;
export const POLICY_ACCEPT = POLICY_EXTENSIONS.join(',');
export const POLICY_MAX_BYTES = 10 * 1024 * 1024;

export function policyStatusTone(status: PolicyStatusCode): BadgeTone {
  return status === 2 ? 'success' : status === 3 ? 'neutral' : 'info';
}

/** "3 of 4 (75%)"; "Nobody to ask yet" without employees. */
export function ackLabel(acknowledged: number, audience: number): string {
  if (audience === 0) return 'Nobody to ask yet';
  return `${acknowledged} of ${audience} (${ackPercent(acknowledged, audience)}%)`;
}

/** Whole percent acknowledged, 0–100. */
export function ackPercent(acknowledged: number, audience: number): number {
  if (audience <= 0) return 0;
  return Math.min(100, Math.round((acknowledged / audience) * 100));
}

/** Why a chosen file cannot be attached, or null when it can. */
export function policyFileProblem(file: Pick<File, 'name' | 'size'> | null | undefined): string | null {
  if (!file) return PolicyMessages.ChooseFile;
  const dot = file.name.lastIndexOf('.');
  const ext = dot < 0 ? '' : file.name.slice(dot).toLowerCase();
  if (!(POLICY_EXTENSIONS as readonly string[]).includes(ext)) return PolicyMessages.FileType;
  if (file.size === 0) return PolicyMessages.FileEmpty;
  if (file.size > POLICY_MAX_BYTES) return PolicyMessages.FileTooLarge;
  return null;
}
