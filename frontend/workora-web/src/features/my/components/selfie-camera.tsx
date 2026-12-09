'use client';

import { Camera, RotateCcw } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Modal } from '@workora/shared/components/ui/modal';
import { SelfServiceMessages as Msg } from '@/features/my/messages';

const MAX_SIDE = 960;
const MAX_BYTES = 5 * 1024 * 1024;

/** Draws a video frame or picture onto a canvas no bigger than MAX_SIDE and returns it as a JPEG. */
function toJpeg(source: CanvasImageSource, width: number, height: number): Promise<Blob | null> {
  const scale = Math.min(1, MAX_SIDE / Math.max(width, height));
  const canvas = document.createElement('canvas');
  canvas.width = Math.round(width * scale);
  canvas.height = Math.round(height * scale);
  canvas.getContext('2d')?.drawImage(source, 0, 0, canvas.width, canvas.height);
  return new Promise((resolve) => canvas.toBlob(resolve, 'image/jpeg', 0.85));
}

/**
 * Takes a selfie with the front camera for a check-in or check-out (FR-17.1). Without camera access (or on browsers without it)
 * the phone's own camera or a photo can be picked instead.
 */
export function SelfieCamera({ open, title, busy, onCancel, onTaken }: {
  open: boolean; title: string; busy: boolean; onCancel: () => void; onTaken: (photo: Blob) => void;
}) {
  const video = useRef<HTMLVideoElement>(null);
  const picker = useRef<HTMLInputElement>(null);
  const stream = useRef<MediaStream | null>(null);
  const [live, setLive] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);
  const [photo, setPhoto] = useState<{ blob: Blob; url: string } | null>(null);

  const stop = useCallback(() => {
    stream.current?.getTracks().forEach((t) => t.stop());
    stream.current = null;
    setLive(false);
  }, []);

  const start = useCallback(async () => {
    setProblem(null);
    if (typeof navigator === 'undefined' || !navigator.mediaDevices?.getUserMedia) { setProblem(Msg.CameraUnsupported); return; }
    try {
      const s = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'user', width: { ideal: 1280 } }, audio: false });
      stream.current = s;
      if (video.current) { video.current.srcObject = s; await video.current.play().catch(() => undefined); }
      setLive(true);
    } catch (e) {
      setProblem(e instanceof DOMException && e.name === 'NotAllowedError' ? Msg.CameraDenied : Msg.CameraUnavailable);
    }
  }, []);

  useEffect(() => {
    if (!open) return;
    setPhoto(null);
    void start();
    return () => stop();
  }, [open, start, stop]);

  useEffect(() => () => { if (photo) URL.revokeObjectURL(photo.url); }, [photo]);

  const keep = (blob: Blob | null) => {
    if (!blob) { setProblem(Msg.PhotoNotTaken); return; }
    if (blob.size > MAX_BYTES) { setProblem(Msg.PhotoTooLarge); return; }
    stop();
    setPhoto({ blob, url: URL.createObjectURL(blob) });
  };

  const snap = async () => {
    const v = video.current;
    if (!v || !v.videoWidth) return;
    keep(await toJpeg(v, v.videoWidth, v.videoHeight));
  };

  const picked = async (file: File | undefined) => {
    if (!file) return;
    if (!file.type.startsWith('image/')) { setProblem(Msg.PhotoNotImage); return; }
    try {
      const bitmap = await createImageBitmap(file);
      keep(await toJpeg(bitmap, bitmap.width, bitmap.height));
      bitmap.close();
    } catch {
      setProblem(Msg.PhotoNotImage);
    }
  };

  const retake = () => { setPhoto(null); void start(); };

  return (
    <Modal
      open={open}
      onOpenChange={(v) => { if (!v && !busy) onCancel(); }}
      title={title}
      footer={photo ? (
        <>
          <Button variant="secondary" onClick={retake} disabled={busy}><RotateCcw className="h-4 w-4" /> {Msg.Retake}</Button>
          <Button onClick={() => onTaken(photo.blob)} loading={busy}>{Msg.UsePhoto}</Button>
        </>
      ) : (
        <>
          <Button variant="secondary" onClick={onCancel}>{Msg.Cancel}</Button>
          {live && <Button onClick={snap}><Camera className="h-4 w-4" /> {Msg.TakePhoto}</Button>}
        </>
      )}
    >
      <div className="space-y-3">
        <div className="mx-auto aspect-[3/4] w-full max-w-xs overflow-hidden rounded-lg bg-slate-900">
          {photo
            // eslint-disable-next-line @next/next/no-img-element -- a local blob URL of the photo just taken
            ? <img src={photo.url} alt={Msg.YourSelfie} className="h-full w-full object-cover" />
            : <video ref={video} playsInline muted className={live ? 'h-full w-full -scale-x-100 object-cover' : 'hidden'} aria-label={Msg.CameraPreview} />}
        </div>
        {problem && <p role="alert" className="text-sm text-red-600">{problem}</p>}
        {!photo && !live && (
          <p className="text-sm text-slate-600 dark:text-slate-400">
            {Msg.OrPickPhoto}{' '}
            <button type="button" className="font-medium text-brand-700 underline dark:text-brand-300" onClick={() => picker.current?.click()}>{Msg.OpenCamera}</button>
          </p>
        )}
        <input ref={picker} type="file" accept="image/*" capture="user" className="hidden"
          onChange={(e) => { void picked(e.target.files?.[0]); e.target.value = ''; }} />
      </div>
    </Modal>
  );
}
