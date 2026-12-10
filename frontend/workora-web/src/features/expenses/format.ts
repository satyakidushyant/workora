import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { ExpenseStatusCode } from './types';

export const RECEIPT_MAX_BYTES = 5 * 1024 * 1024;
export const RECEIPT_ACCEPT = '.pdf,.jpg,.jpeg,.png,.webp';
const RECEIPT_EXTENSIONS = ['pdf', 'jpg', 'jpeg', 'png', 'webp'];

export function expenseTone(status: ExpenseStatusCode): BadgeTone {
  return status === 1 ? 'warning' : status === 2 ? 'info' : status === 3 ? 'info' : status === 4 ? 'success' : status === 6 ? 'neutral' : 'danger';
}

/** Why a receipt file cannot be sent, or null when it is fine. */
export function receiptProblem(file: { name: string; size: number } | null | undefined): string | null {
  if (!file) return null;
  const ext = file.name.split('.').pop()?.toLowerCase() ?? '';
  if (!RECEIPT_EXTENSIONS.includes(ext)) return 'Attach a PDF, JPG, PNG or WEBP file';
  if (file.size === 0) return 'The file is empty';
  if (file.size > RECEIPT_MAX_BYTES) return 'The receipt can be at most 5 MB';
  return null;
}

/** Where a claim is in its approval, in words for the claimant. */
export function expenseStage(status: ExpenseStatusCode): string {
  switch (status) {
    case 1: return 'Waiting for your manager or finance';
    case 2: return 'Waiting for finance';
    case 3: return 'Will be paid with the next payroll';
    case 4: return 'Paid with payroll';
    case 6: return 'Withdrawn by you';
    default: return 'Rejected';
  }
}
