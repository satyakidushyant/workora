'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { FileLimits, photosOf, photosProblem } from '../format';
import { coord, currentPosition } from '../geo';
import { useRefreshField } from '../hooks/useField';
import { FieldMessages as Msg } from '../messages';
import { fieldService as svc } from '../services/field.service';
import { FieldFileKind, type FieldVisit } from '../types';
import { SignaturePad } from './signature-pad';

/**
 * Check out of the open visit with notes, the client's signature and photos (FR-27.2); the location is added when the device gives
 * one. The signature and photos are sent first, each only once, so trying again after an error does not send them twice.
 */
export function CheckOutModal({ visit, onOpenChange }: { visit: FieldVisit | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshField();
  const [notes, setNotes] = useState('');
  const [signedBy, setSignedBy] = useState('');
  const [signature, setSignature] = useState<Blob | null>(null);
  const [photos, setPhotos] = useState<File[]>([]);
  const [padKey, setPadKey] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    if (visit) { setNotes(''); setSignedBy(''); setSignature(null); setPhotos([]); setError(null); setPadKey((k) => k + 1); }
  }, [visit]);
  if (!visit) return <Modal open={false} onOpenChange={onOpenChange} title="" />;

  const existing = photosOf(visit.files ?? []).length;
  const left = Math.max(0, FileLimits.MaxPhotos - existing);
  const choose = (list: FileList | null) => {
    const chosen = Array.from(list ?? []);
    setError(photosProblem(chosen, existing));
    setPhotos(photosProblem(chosen, existing) ? [] : chosen);
  };

  const run = async () => {
    if (signature && !signedBy.trim()) { setError(Msg.SignerRequired); return; }
    setBusy(true);
    setError(null);
    const position = await currentPosition().catch(() => null);
    const where = position ? { latitude: coord(position.latitude), longitude: coord(position.longitude) } : {};
    try {
      if (signature) {
        await svc.addFile(visit.id, FieldFileKind.Signature, signature, 'signature.png', { signedBy: signedBy.trim(), ...where });
        setSignature(null);
        setPadKey((k) => k + 1);
      }
      for (const [i, f] of photos.entries()) {
        await svc.addFile(visit.id, FieldFileKind.Photo, f, f.name, where);
        setPhotos(photos.slice(i + 1));
      }
      await svc.checkOut(visit.id, { notes: notes.trim() || null, latitude: where.latitude ?? null, longitude: where.longitude ?? null });
      toast.success(Msg.CheckedOut);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message);
      await refresh();
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open onOpenChange={onOpenChange} title={Msg.CheckOutTitle(visit.clientName)}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button loading={busy} onClick={run}>{Msg.CheckOut}</Button></>}>
      <div className="space-y-4">
        {error && <p role="alert" className="text-sm text-red-600">{error}</p>}
        <Field label={Msg.Notes} htmlFor="fv-notes" hint={Msg.NotesHint}>
          <Textarea id="fv-notes" rows={3} maxLength={1000} value={notes} onChange={(e) => setNotes(e.target.value)} />
        </Field>
        <fieldset className="space-y-2">
          <legend className="text-sm font-medium text-slate-700 dark:text-slate-300">{Msg.Signature}</legend>
          <p className="text-xs text-slate-500">{Msg.SignatureHint}</p>
          <SignaturePad key={padKey} onChange={setSignature} />
          <Field label={Msg.SignedBy} htmlFor="fv-signed-by">
            <Input id="fv-signed-by" maxLength={150} value={signedBy} onChange={(e) => setSignedBy(e.target.value)} autoComplete="off" />
          </Field>
        </fieldset>
        {left > 0 && (
          <Field label={Msg.Photos} htmlFor="fv-photos" hint={photos.length > 0 ? Msg.ChosenPhotos(photos.length) : Msg.PhotosHint(left)}>
            <Input id="fv-photos" type="file" multiple accept={FileLimits.PhotoTypes.join(',')} onChange={(e) => choose(e.target.files)} />
          </Field>
        )}
      </div>
    </Modal>
  );
}
