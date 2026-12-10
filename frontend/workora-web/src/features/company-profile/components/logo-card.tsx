'use client';

import { ImageUp, Trash2 } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { companySetupService as svc } from '@/features/company-setup/services/company-setup.service';
import type { CompanyRecord } from '@/features/company-setup/types';
import { LOGO_TYPES, logoFileError } from '../logo';
import { CompanyProfileMessages as Msg } from '../messages';

/** The active company's logo: shown to everyone who sees the profile; uploaded, replaced or removed by those who may edit it. */
export function LogoCard({ company, canEdit, onSaved }: { company: CompanyRecord; canEdit: boolean; onSaved: (c: CompanyRecord) => void }) {
  const [url, setUrl] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [confirmRemove, setConfirmRemove] = useState(false);
  const [version, setVersion] = useState(0);
  const input = useRef<HTMLInputElement>(null);

  useEffect(() => {
    let current: string | null = null;
    let live = true;
    if (company.hasLogo) {
      svc.logoUrl().then((u) => { if (live) { current = u; setUrl(u); } else if (u) URL.revokeObjectURL(u); }).catch(() => setUrl(null));
    } else {
      setUrl(null);
    }
    return () => { live = false; if (current) URL.revokeObjectURL(current); };
  }, [company.hasLogo, company.uuid, version]);

  const upload = async (file: File | undefined) => {
    if (!file) return;
    const problem = logoFileError(file);
    setError(problem);
    if (problem) return;
    setBusy(true);
    try {
      const saved = await svc.uploadLogo(file);
      // Reload the picture even when the company already had a logo.
      setVersion((v) => v + 1);
      onSaved(saved);
      toast.success(Msg.LogoSaved);
    } catch (e) {
      setError(ApiError.from(e).message || Msg.LogoFailed);
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  };

  const remove = async () => {
    try {
      onSaved(await svc.removeLogo());
      toast.success(Msg.LogoRemoved);
    } catch (e) {
      toast.error(ApiError.from(e).message || Msg.LogoFailed);
      throw e;
    }
  };

  return (
    <Card>
      <CardHeader title={Msg.Logo} description={Msg.LogoHint} />
      <div className="flex flex-wrap items-center gap-4 p-4">
        <div className="flex h-20 w-48 items-center justify-center rounded-md border border-dashed border-slate-200 bg-slate-50 p-2 dark:border-slate-700 dark:bg-slate-900">
          {url
            // eslint-disable-next-line @next/next/no-img-element -- a private object URL, not a static asset
            ? <img src={url} alt={Msg.LogoAlt} className="max-h-full max-w-full object-contain" />
            : <span className="text-xs text-slate-500">{Msg.NoLogo}</span>}
        </div>
        {canEdit && (
          <div className="flex flex-wrap gap-2">
            <input ref={input} type="file" accept={LOGO_TYPES.join(',')} className="hidden" aria-label={Msg.UploadLogo}
              onChange={(e) => upload(e.target.files?.[0])} />
            <Button size="sm" variant="secondary" loading={busy} onClick={() => input.current?.click()}>
              <ImageUp className="h-4 w-4" aria-hidden /> {company.hasLogo ? Msg.ReplaceLogo : Msg.UploadLogo}
            </Button>
            {company.hasLogo && (
              <Button size="sm" variant="secondary" disabled={busy} onClick={() => setConfirmRemove(true)}>
                <Trash2 className="h-4 w-4" aria-hidden /> {Msg.RemoveLogo}
              </Button>
            )}
          </div>
        )}
        {error && <p role="alert" className="w-full text-sm text-red-600">{error}</p>}
      </div>
      <ConfirmModal open={confirmRemove} onOpenChange={setConfirmRemove} title={Msg.RemoveLogoTitle} description={Msg.RemoveLogoBody}
        confirmLabel={Msg.RemoveLogo} danger onConfirm={remove} />
    </Card>
  );
}
