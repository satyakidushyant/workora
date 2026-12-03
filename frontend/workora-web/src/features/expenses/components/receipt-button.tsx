'use client';

import { Paperclip } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { expensesService as svc } from '../services/expenses.service';
import type { ExpenseClaim } from '../types';

/** Opens a claim's receipt in a new tab. */
export function ReceiptButton({ claim }: { claim: ExpenseClaim }) {
  const [busy, setBusy] = useState(false);
  if (!claim.hasReceipt) return <span className="text-sm text-slate-500">No receipt attached</span>;

  const open = async () => {
    setBusy(true);
    try {
      await svc.openReceipt(claim.id);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Button variant="secondary" size="sm" onClick={open} loading={busy}>
      <Paperclip className="h-4 w-4" aria-hidden /> {claim.receiptFileName ?? 'Receipt'}
    </Button>
  );
}
