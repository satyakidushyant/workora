'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import type { TenantProfile } from '@/features/platform/types';
import { OpenAsOrganizationMessages as M, PORTAL_URL } from '../messages';
import { openAsOrganizationSchema, type OpenAsOrganizationForm } from '../schemas/open-as-organization.schema';
import { supportService } from '../services/support.service';

/**
 * Asks why, then opens the organization in the portal in a new tab (FR-AC.5). The tab is opened before the API call,
 * while the click still counts, so pop-up blockers allow it; the one-time code goes in the URL fragment.
 */
export function OpenAsOrganizationModal({ org, open, onOpenChange }: { org: TenantProfile; open: boolean; onOpenChange: (v: boolean) => void }) {
  const canWrite = useHasPermission('superadmin.tenant.write');
  const [busy, setBusy] = useState(false);
  const { register, handleSubmit, reset, setError, formState: { errors } } = useForm<OpenAsOrganizationForm>({
    resolver: zodResolver(openAsOrganizationSchema),
    defaultValues: { reason: '', allowChanges: false },
  });

  const close = () => { reset(); onOpenChange(false); };

  const onSubmit = async ({ reason, allowChanges }: OpenAsOrganizationForm) => {
    const tab = window.open('about:blank', '_blank');
    if (!tab) {
      toast.error(M.PopupBlocked);
      return;
    }
    tab.opener = null;
    setBusy(true);
    try {
      const { code } = await supportService.handoff(org.uuid, reason.trim(), canWrite && allowChanges);
      tab.location.href = `${PORTAL_URL}/support#code=${encodeURIComponent(code)}`;
      close();
    } catch (e) {
      tab.close();
      const rest = applyServerErrors(e, setError, ['reason']);
      if (rest) toast.error(rest);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={(v) => (v ? onOpenChange(true) : close())}
      title={M.Title(org.name)}
      description={M.Description}
      footer={<><Button variant="secondary" onClick={close}>{M.Cancel}</Button><Button type="submit" form="open-org-form" loading={busy}>{M.Open}</Button></>}
    >
      <form id="open-org-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        <Field label={M.Reason} htmlFor="open-org-reason" error={errors.reason?.message}>
          <Textarea id="open-org-reason" rows={3} maxLength={500} placeholder={M.ReasonPlaceholder} aria-invalid={!!errors.reason} {...register('reason')} />
        </Field>
        {canWrite && <Checkbox label={M.AllowChanges} hint={M.AllowChangesHint} {...register('allowChanges')} />}
      </form>
    </Modal>
  );
}
