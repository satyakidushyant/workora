'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { EmployeePicker } from '@/features/employees/components/employee-picker';

/** Choose one employee and run an action with them (empty allowed when `allowNone`). */
export function EmployeeChoiceModal({ open, onOpenChange, title, description, label, confirmLabel, allowNone, initial, onConfirm }: {
  open: boolean;
  onOpenChange: (v: boolean) => void;
  title: string;
  description?: string;
  label: string;
  confirmLabel: string;
  allowNone?: string;
  initial?: number | null;
  onConfirm: (employeeId: number | null) => Promise<void>;
}) {
  const [value, setValue] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => { if (open) { setValue(initial ?? null); setError(null); } }, [open, initial]);

  const confirm = async () => {
    if (!value && !allowNone) { setError('Choose an employee.'); return; }
    setBusy(true);
    setError(null);
    try {
      await onConfirm(value);
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={title} description={description}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button loading={busy} onClick={confirm}>{confirmLabel}</Button>
      </>}>
      <div className="space-y-4">
        {error && <Alert tone="danger" title={error} />}
        <Field label={label} htmlFor="ec-emp" hint={allowNone}>
          <EmployeePicker id="ec-emp" value={value} onChange={(v) => setValue(v ?? null)} />
        </Field>
      </div>
    </Modal>
  );
}
