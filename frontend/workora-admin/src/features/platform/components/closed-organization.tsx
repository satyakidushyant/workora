'use client';

import { Download, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { ClosedOrganizationMessages as M, PurgeAfterDays } from '../messages';
import { platformService } from '../services/platform.service';
import type { TenantProfile } from '../types';

/** The data of a cancelled organization: when it goes, a download, and deleting it now (FR-02.9). */
export function ClosedOrganizationCard({ org, onPurged }: { org: TenantProfile; onPurged: () => void }) {
  const [downloading, setDownloading] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const purged = !!org.dataPurgedAt;

  const download = async () => {
    setDownloading(true);
    try {
      await platformService.exportData(org.uuid, org.code);
      toast.success(M.Downloaded);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setDownloading(false);
    }
  };

  return (
    <Card className="mb-6">
      <CardHeader title={M.Title} actions={!purged && (
        <div className="flex gap-2">
          <Button size="sm" variant="secondary" onClick={download} loading={downloading}>
            <Download className="h-4 w-4" aria-hidden /> {downloading ? M.Downloading : M.Download}
          </Button>
          <Button size="sm" variant="danger" onClick={() => setDeleting(true)}><Trash2 className="h-4 w-4" aria-hidden /> {M.Delete}</Button>
        </div>
      )} />
      <CardBody>
        {purged
          ? <div className="mb-4"><Alert tone="info" title={M.Purged} /></div>
          : <p className="mb-4 text-sm text-slate-600 dark:text-slate-400">{M.Text(PurgeAfterDays)}</p>}
        <DefinitionList items={[
          { label: M.CancelledOn, value: formatDate(org.cancelledAt) },
          purged ? { label: M.PurgedOn, value: formatDate(org.dataPurgedAt) } : { label: M.DeletedOn, value: formatDate(org.purgeDueAt) },
        ]} />
      </CardBody>
      <PurgeModal org={org} open={deleting} onOpenChange={setDeleting} onDone={onPurged} />
    </Card>
  );
}

/** Asks for the organization's code before deleting its data. */
function PurgeModal({ org, open, onOpenChange, onDone }: { org: TenantProfile; open: boolean; onOpenChange: (v: boolean) => void; onDone: () => void }) {
  const [code, setCode] = useState('');
  const [busy, setBusy] = useState(false);
  const matches = code.trim().toLowerCase() === org.code.toLowerCase();

  const close = (v: boolean) => { if (!v) setCode(''); onOpenChange(v); };
  const purge = async () => {
    setBusy(true);
    try {
      const { counts } = await platformService.purgeData(org.uuid, code.trim());
      toast.success(M.Deleted(Object.values(counts).reduce((a, b) => a + b, 0)));
      close(false);
      onDone();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={open} onOpenChange={close} title={M.DeleteTitle(org.name)} description={M.DeleteText}
      footer={<><Button variant="secondary" onClick={() => close(false)}>{M.Cancel}</Button>
        <Button variant="danger" onClick={purge} loading={busy} disabled={!matches}>{M.Delete}</Button></>}>
      <Field label={M.ConfirmLabel(org.code)} htmlFor="purge-code" error={code.trim() && !matches ? M.CodeMismatch : undefined}>
        <Input id="purge-code" autoComplete="off" value={code} onChange={(e) => setCode(e.target.value)} />
      </Field>
    </Modal>
  );
}
