'use client';

import { useEffect, useRef, useState } from 'react';
import { Camera, X } from 'lucide-react';
import { Button } from '@workora/shared/components/ui/button';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { FileLimits, photosOf, photosProblem, signatureOf, timeOf } from '../format';
import { coord, currentPosition } from '../geo';
import { useRefreshField } from '../hooks/useField';
import { FieldMessages as Msg } from '../messages';
import { fieldService as svc } from '../services/field.service';
import { FieldFileKind, type FieldVisit, type FieldVisitFile } from '../types';

/** A visit image, fetched with the caller's sign-in and shown from memory; opens full size in a new tab. */
function StoredImage({ visitId, file, alt, className }: { visitId: number; file: FieldVisitFile; alt: string; className: string }) {
  const [url, setUrl] = useState<string | null>(null);
  const [failed, setFailed] = useState(false);
  useEffect(() => {
    let gone = false;
    let made: string | null = null;
    svc.fileUrl(visitId, file.id)
      .then((u) => { if (gone) URL.revokeObjectURL(u); else { made = u; setUrl(u); } })
      .catch(() => { if (!gone) setFailed(true); });
    return () => { gone = true; if (made) URL.revokeObjectURL(made); };
  }, [visitId, file.id]);

  if (failed) return <span className={cn(className, 'grid place-items-center text-center text-[10px] text-slate-400')}>{Msg.FileUnavailable}</span>;
  if (!url) return <span className={cn(className, 'block animate-pulse bg-slate-100 dark:bg-slate-800')} aria-hidden />;
  return (
    <a href={url} target="_blank" rel="noopener noreferrer" className="block">
      {/* eslint-disable-next-line @next/next/no-img-element -- a blob URL fetched with the sign-in; next/image cannot optimise it */}
      <img src={url} alt={alt} className={className} />
    </a>
  );
}

function RemoveButton({ label, onClick, disabled }: { label: string; onClick: () => void; disabled: boolean }) {
  return (
    <button type="button" aria-label={label} title={label} onClick={onClick} disabled={disabled}
      className="absolute -right-1.5 -top-1.5 grid h-5 w-5 place-items-center rounded-full bg-slate-900/80 text-white hover:bg-red-600 disabled:opacity-50">
      <X className="h-3 w-3" aria-hidden />
    </button>
  );
}

/**
 * A visit's client signature and photos (FR-27.2). When `editable` (the caller's own visit, open or checked out today) photos can
 * be added and the signature and photos removed.
 */
export function VisitFiles({ visit, editable }: { visit: FieldVisit; editable: boolean }) {
  const refresh = useRefreshField();
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const files = visit.files ?? [];
  const signature = signatureOf(files);
  const photos = photosOf(files);
  if (!signature && photos.length === 0 && !editable) return null;

  const run = async (work: () => Promise<void>, done: string) => {
    setBusy(true);
    try {
      await work();
      toast.success(done);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
      await refresh();
    }
  };
  const addPhotos = (list: FileList | null) => {
    const chosen = Array.from(list ?? []);
    if (chosen.length === 0) return;
    const problem = photosProblem(chosen, photos.length);
    if (problem) { toast.error(problem); if (input.current) input.current.value = ''; return; }
    void run(async () => {
      const position = await currentPosition().catch(() => null);
      const where = position ? { latitude: coord(position.latitude), longitude: coord(position.longitude) } : {};
      for (const f of chosen) await svc.addFile(visit.id, FieldFileKind.Photo, f, f.name, where);
    }, Msg.PhotoAdded);
  };
  const remove = (fileId: number) => void run(async () => { await svc.removeFile(visit.id, fileId); }, Msg.Removed);

  return (
    <div className="mt-2 flex flex-wrap items-end gap-3">
      {signature && (
        <figure className="relative">
          <StoredImage visitId={visit.id} file={signature} alt={Msg.SignatureAlt(signature.signedBy ?? '')}
            className="h-16 w-40 rounded border border-slate-200 bg-white object-contain dark:border-slate-700" />
          {editable && <RemoveButton label={Msg.RemoveSignature} onClick={() => remove(signature.id)} disabled={busy} />}
          <figcaption className="mt-0.5 text-xs text-slate-500">{Msg.SignedByLine(signature.signedBy ?? '', timeOf(signature.takenAt))}</figcaption>
        </figure>
      )}
      {photos.map((p, i) => (
        <div key={p.id} className="relative">
          <StoredImage visitId={visit.id} file={p} alt={Msg.PhotoAlt(i + 1)} className="h-16 w-16 rounded border border-slate-200 object-cover dark:border-slate-700" />
          {editable && <RemoveButton label={Msg.RemovePhoto(i + 1)} onClick={() => remove(p.id)} disabled={busy} />}
        </div>
      ))}
      {editable && photos.length < FileLimits.MaxPhotos && (
        <>
          <input ref={input} type="file" accept={FileLimits.PhotoTypes.join(',')} multiple className="sr-only" tabIndex={-1} aria-hidden
            onChange={(e) => addPhotos(e.target.files)} />
          <Button type="button" variant="secondary" size="sm" loading={busy} onClick={() => input.current?.click()}>
            <Camera className="h-3.5 w-3.5" aria-hidden /> {Msg.AddPhoto}
          </Button>
        </>
      )}
    </div>
  );
}
