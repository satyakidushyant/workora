'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { coord, currentPosition } from '../geo';
import { useRefreshField } from '../hooks/useField';
import { FieldMessages as Msg } from '../messages';
import { fieldService as svc } from '../services/field.service';
import type { FieldVisit } from '../types';

/** Check out of the open visit with notes; the location is added when the device gives one. */
export function CheckOutModal({ visit, onOpenChange }: { visit: FieldVisit | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshField();
  const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (visit) { setNotes(''); setError(null); } }, [visit]);
  if (!visit) return <Modal open={false} onOpenChange={onOpenChange} title="" />;

  const run = async () => {
    setBusy(true);
    setError(null);
    const position = await currentPosition().catch(() => null);
    try {
      await svc.checkOut(visit.id, { notes: notes.trim() || null, latitude: position ? coord(position.latitude) : null, longitude: position ? coord(position.longitude) : null });
      toast.success(Msg.CheckedOut);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open onOpenChange={onOpenChange} title={Msg.CheckOutTitle(visit.clientName)}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button loading={busy} onClick={run}>{Msg.CheckOut}</Button></>}>
      <div className="space-y-3">
        {error && <p role="alert" className="text-sm text-red-600">{error}</p>}
        <Field label={Msg.Notes} htmlFor="fv-notes" hint={Msg.NotesHint}>
          <Textarea id="fv-notes" rows={4} maxLength={1000} value={notes} onChange={(e) => setNotes(e.target.value)} />
        </Field>
      </div>
    </Modal>
  );
}
