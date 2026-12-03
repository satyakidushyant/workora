'use client';

import { useState, type ReactNode } from 'react';
import { Button } from './button';
import { Modal } from './modal';

/** Yes/no dialog for actions that change or remove data. `onConfirm` may throw to keep the dialog open. */
export function ConfirmModal({ open, onOpenChange, title, description, confirmLabel, danger, onConfirm }: {
  open: boolean; onOpenChange: (v: boolean) => void; title: string; description?: ReactNode; confirmLabel: string; danger?: boolean;
  onConfirm: () => Promise<void>;
}) {
  const [busy, setBusy] = useState(false);
  const run = async () => {
    setBusy(true);
    try {
      await onConfirm();
      onOpenChange(false);
    } catch {
      // The caller reports the error.
    } finally {
      setBusy(false);
    }
  };
  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={title}
      description={description}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button variant={danger ? 'danger' : 'primary'} loading={busy} onClick={run}>{confirmLabel}</Button></>}
    />
  );
}
