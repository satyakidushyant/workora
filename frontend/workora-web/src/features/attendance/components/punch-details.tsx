'use client';

import { Camera, MapPin } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Modal } from '@workora/shared/components/ui/modal';
import { AttendanceMessages as Msg } from '../messages';
import { distanceText, mapLink, punchMethodLabel, sideOf, type PunchFields, type Side } from '../punch';
import { attendanceService } from '../services/attendance.service';

/** A selfie, fetched with the caller's sign-in and shown from memory. */
function SelfieModal({ target, onClose }: { target: { recordId: number; side: Side; name: string } | null; onClose: () => void }) {
  const [url, setUrl] = useState<string | null>(null);
  const [failed, setFailed] = useState<string | null>(null);
  useEffect(() => {
    if (!target) return;
    let gone = false;
    let made: string | null = null;
    setUrl(null);
    setFailed(null);
    attendanceService.selfieUrl(target.recordId, target.side)
      .then((u) => { if (gone) URL.revokeObjectURL(u); else { made = u; setUrl(u); } })
      .catch((e: Error) => { if (!gone) setFailed(e.message || Msg.SelfieUnavailable); });
    return () => { gone = true; if (made) URL.revokeObjectURL(made); };
  }, [target]);

  return (
    <Modal open={!!target} onOpenChange={(v) => { if (!v) onClose(); }} title={target ? Msg.SelfieTitle(target.name, target.side) : ''}>
      {failed ? <p className="text-sm text-red-600">{failed}</p>
        : !url ? <div className="mx-auto aspect-[3/4] w-full max-w-xs animate-pulse rounded-lg bg-slate-100 dark:bg-slate-800" aria-hidden />
          : (
            // eslint-disable-next-line @next/next/no-img-element -- a blob URL fetched with the sign-in; next/image cannot optimise it
            <img src={url} alt={target ? Msg.SelfieTitle(target.name, target.side) : ''} className="mx-auto max-h-[70vh] rounded-lg" />
          )}
    </Modal>
  );
}

/** How a time was made, where (distance from the branch, with a map link) and its selfie, under the time in the register. */
export function PunchDetails({ row, side, recordId, name }: { row: PunchFields; side: Side; recordId: number | null; name: string }) {
  const [open, setOpen] = useState(false);
  const s = sideOf(row, side);
  const method = punchMethodLabel(s.method);
  if (!method && s.latitude == null && !s.hasSelfie) return null;
  const distance = distanceText(s.distance);

  return (
    <span className="mt-0.5 flex flex-wrap items-center gap-x-2 gap-y-0.5 text-xs text-slate-500" onClick={(e) => e.stopPropagation()}>
      {method && <span>{method}</span>}
      {s.latitude != null && s.longitude != null && (
        <a href={mapLink(s.latitude, s.longitude)} target="_blank" rel="noopener noreferrer"
          className="inline-flex items-center gap-0.5 underline-offset-2 hover:text-brand-700 hover:underline dark:hover:text-brand-300"
          title={Msg.OpenMap}>
          <MapPin className="h-3 w-3" aria-hidden />{distance ? Msg.FromBranch(distance) : Msg.Map}
        </a>
      )}
      {s.hasSelfie && recordId != null && (
        <button type="button" onClick={() => setOpen(true)}
          className="inline-flex items-center gap-0.5 underline-offset-2 hover:text-brand-700 hover:underline dark:hover:text-brand-300">
          <Camera className="h-3 w-3" aria-hidden />{Msg.Selfie}
        </button>
      )}
      <SelfieModal target={open && recordId != null ? { recordId, side, name } : null} onClose={() => setOpen(false)} />
    </span>
  );
}
