'use client';

import { ArrowLeft, Pencil, Plus, Sparkles, Trash2 } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { ChecklistItemModal } from '@/features/onboarding/components/checklist-item-modal';
import { dueDaysLabel } from '@/features/onboarding/format';
import { useChecklist, useRefreshOnboarding } from '@/features/onboarding/hooks/useOnboarding';
import { OnboardingMessages } from '@/features/onboarding/messages';
import { onboardingService as svc } from '@/features/onboarding/services/onboarding.service';
import { OnboardingDocument, OnboardingOwner, type ChecklistItem } from '@/features/onboarding/types';

function Checklist() {
  const canManage = useHasPermission(Permissions.OnboardingManage);
  const refresh = useRefreshOnboarding();
  const { data, error, isLoading, mutate } = useChecklist();
  const [editing, setEditing] = useState<ChecklistItem | null>(null);
  const [adding, setAdding] = useState(false);
  const [removing, setRemoving] = useState<ChecklistItem | null>(null);
  const [suggesting, setSuggesting] = useState(false);

  const addSuggested = async () => {
    setSuggesting(true);
    try {
      await svc.addSuggested();
      toast.success(OnboardingMessages.SuggestedAdded);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setSuggesting(false);
    }
  };

  const remove = async () => {
    try {
      await svc.removeChecklistItem(removing!.id);
      toast.success(OnboardingMessages.ItemRemoved);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  const columns: Column<ChecklistItem>[] = [
    { key: 'title', header: 'Item', cell: (c) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{c.title}</span>
        {c.description && <span className="block text-xs text-slate-500">{c.description}</span>}</span>
    ) },
    { key: 'owner', header: 'Who', cell: (c) => OnboardingOwner[c.owner] },
    { key: 'due', header: 'Due', cell: (c) => <span className="whitespace-nowrap">{dueDaysLabel(c.dueDays)}</span> },
    { key: 'doc', header: 'Document', cell: (c) => c.documentType ? OnboardingDocument[c.documentType] : <span className="text-slate-400">—</span> },
    { key: 'must', header: '', cell: (c) => c.isMandatory ? <Badge tone="info">Must</Badge> : <Badge>Optional</Badge> },
    ...(canManage ? [{ key: 'act', header: '', cell: (c: ChecklistItem) => (
      <span className="flex justify-end gap-1">
        <Button size="icon" variant="ghost" aria-label={`Edit ${c.title}`} onClick={(e) => { e.stopPropagation(); setEditing(c); }}><Pencil className="h-4 w-4" /></Button>
        <Button size="icon" variant="ghost" aria-label={`Remove ${c.title}`} onClick={(e) => { e.stopPropagation(); setRemoving(c); }}><Trash2 className="h-4 w-4" /></Button>
      </span>
    ) }] : []),
  ];

  return (
    <>
      <Link href="/app/onboarding" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
        <ArrowLeft className="h-4 w-4" /> Onboarding
      </Link>
      <PageHeader title="Onboarding checklist" description="What every new joiner of this company goes through. Each onboarding gets a copy when it starts."
        actions={canManage && <Button onClick={() => setAdding(true)}><Plus className="h-4 w-4" aria-hidden /> Add item</Button>} />
      <CompanyNote />
      <Card>
        <DataTable
          columns={columns}
          rows={data}
          rowKey={(c) => String(c.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          empty={<EmptyState title="The checklist is empty"
            description="Onboarding cannot start without it. Start from the usual Indian joining items (documents, IT setup, PF and bank details) and change them to suit you."
            action={canManage && <Button loading={suggesting} onClick={addSuggested}><Sparkles className="h-4 w-4" aria-hidden /> Add the usual items</Button>} />}
        />
      </Card>
      <ChecklistItemModal item={editing} open={adding || editing !== null} onOpenChange={(v) => { if (!v) { setAdding(false); setEditing(null); } }} />
      <ConfirmModal open={removing !== null} onOpenChange={(v) => !v && setRemoving(null)} danger
        title={`Remove "${removing?.title ?? ''}"?`} confirmLabel="Remove"
        description="New onboardings will not get it. Onboardings already running keep their copy."
        onConfirm={remove} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.OnboardingView}><Checklist /></RequirePermission>;
}
