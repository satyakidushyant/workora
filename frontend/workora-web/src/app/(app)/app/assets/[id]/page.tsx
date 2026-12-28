'use client';

import { ArrowLeft, Archive, Pencil, Undo2, UserPlus, Wrench } from 'lucide-react';
import Link from 'next/link';
import { use, useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { AssetFormModal } from '@/features/assets/components/asset-form-modal';
import { AssetStatusBadge, RepairStateBadge } from '@/features/assets/components/asset-status';
import { AssignAssetModal } from '@/features/assets/components/assign-asset-modal';
import { RepairedModal, SendToRepairModal } from '@/features/assets/components/repair-modals';
import { ReturnAssetModal } from '@/features/assets/components/return-asset-modal';
import { assetActions, daysBetween, heldFor, repairTook } from '@/features/assets/format';
import { useAsset, useRefreshAssets } from '@/features/assets/hooks/useAssets';
import { assetsService as svc } from '@/features/assets/services/assets.service';
import { formatMoney } from '@/features/payroll/format';
import { localToday } from '@/lib/dates';
import { AssetMessages } from '@/features/assets/messages';

type Dialog = 'edit' | 'assign' | 'return' | 'repair' | 'repaired' | 'retire' | null;

function AssetDetail({ id }: { id: string }) {
  const { data, error, isLoading, mutate } = useAsset(id);
  const refresh = useRefreshAssets();
  const canManage = useHasPermission(Permissions.AssetsManage);
  const [dialog, setDialog] = useState<Dialog>(null);
  const close = (v: boolean) => !v && setDialog(null);

  const back = <Link href="/app/assets" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Assets</Link>;
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{back}<Skeleton className="h-40" /></>;

  const a = data.asset;
  const can = assetActions(a.status);
  const openRepair = data.repairs.find((r) => !r.returnedDate);
  const lastBack = [data.history.find((h) => h.returnedDate)?.returnedDate, data.repairs.find((r) => r.returnedDate)?.returnedDate]
    .filter((d): d is string => !!d).sort().at(-1);
  const retire = async () => {
    try {
      await svc.retire(a.id);
      toast.success(AssetMessages.AssetRetired);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  return (
    <>
      {back}
      <PageHeader
        title={`${a.assetTag} · ${a.name}`}
        description={<span className="flex items-center gap-2"><AssetStatusBadge status={a.status} /> {a.category}</span>}
        actions={canManage && (
          <div className="flex flex-wrap gap-2">
            {can.assign && <Button onClick={() => setDialog('assign')}><UserPlus className="h-4 w-4" aria-hidden /> Assign</Button>}
            {can.takeBack && <Button onClick={() => setDialog('return')}><Undo2 className="h-4 w-4" aria-hidden /> Take back</Button>}
            {can.repair && <Button variant="secondary" onClick={() => setDialog('repair')}><Wrench className="h-4 w-4" aria-hidden /> Send to repair</Button>}
            {can.repaired && <Button onClick={() => setDialog('repaired')}><Wrench className="h-4 w-4" aria-hidden /> Back from repair</Button>}
            {can.retire && <Button variant="secondary" onClick={() => setDialog('retire')}><Archive className="h-4 w-4" aria-hidden /> Retire</Button>}
            <Button variant="secondary" onClick={() => setDialog('edit')}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>
          </div>
        )}
      />

      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader title="Details" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Tag', value: a.assetTag },
              { label: 'Category', value: a.category },
              { label: 'Serial number', value: a.serialNumber ?? '—' },
              { label: 'Purchase cost', value: a.purchaseCost != null ? <span className="tabular-nums">{formatMoney(a.purchaseCost)}</span> : '—' },
              { label: 'Purchase date', value: formatDate(a.purchaseDate) },
              { label: 'Added', value: formatDate(a.createdAt) },
              ...(a.notes ? [{ label: 'Notes', value: a.notes }] : []),
            ]} />
          </CardBody>
        </Card>
        <Card>
          <CardHeader title="With" />
          <CardBody>
            {a.holder ? (
              <DefinitionList items={[
                { label: 'Employee', value: <Link href={`/app/employees/${a.holder.employeeId}`} className="font-medium text-brand-600 hover:underline">{a.holder.employeeName}</Link> },
                { label: 'Code', value: a.holder.employeeCode },
                { label: 'Since', value: `${formatDate(a.holder.since)}${daysBetween(a.holder.since, localToday()) > 0 ? ` (${heldFor(a.holder.since, localToday())})` : ''}` },
                ...(data.history[0]?.notes ? [{ label: 'Note', value: data.history[0].notes }] : []),
              ]} />
            ) : (
              <p className="text-sm text-slate-500">
                {a.status === 1 ? 'Not with anyone. It can be assigned.' : a.status === 3 ? `In repair${openRepair ? ` since ${formatDate(openRepair.sentDate)}${openRepair.vendor ? ` with ${openRepair.vendor}` : ''}` : ''}.` : 'Retired; no longer in use.'}
              </p>
            )}
          </CardBody>
        </Card>
      </div>

      <Card className="mt-6">
        <CardHeader title="History" description={data.history.length ? `${data.history.length} hand-over${data.history.length === 1 ? '' : 's'}` : undefined} />
        <CardBody>
          {data.history.length === 0 ? <p className="text-sm text-slate-500">Never assigned.</p> : (
            <ol className="space-y-4 border-l border-slate-200 pl-4 dark:border-slate-700">
              {data.history.map((h) => (
                <li key={h.id} className="relative text-sm">
                  <span className="absolute -left-[21px] top-1.5 h-2.5 w-2.5 rounded-full bg-brand-500" aria-hidden />
                  <p className="font-medium text-slate-900 dark:text-slate-100">
                    <Link href={`/app/employees/${h.employeeId}`} className="hover:underline">{h.employeeName}</Link>
                    <span className="font-normal text-slate-500"> · {formatDate(h.assignedDate)} – {h.returnedDate ? formatDate(h.returnedDate) : 'now'}
                      {h.returnedDate || daysBetween(h.assignedDate, localToday()) > 0 ? ` (${heldFor(h.assignedDate, h.returnedDate ?? localToday())})` : ''}</span>
                  </p>
                  {h.notes && <p className="text-slate-600 dark:text-slate-300">Handed over: {h.notes}</p>}
                  {h.returnCondition && <p className="text-slate-600 dark:text-slate-300">Returned: {h.returnCondition}</p>}
                </li>
              ))}
            </ol>
          )}
        </CardBody>
      </Card>

      <Card className="mt-6">
        <CardHeader title="Repairs" description={data.repairs.length
          ? `${data.repairs.length} repair${data.repairs.length === 1 ? '' : 's'}${data.repairCost > 0 ? `, ${formatMoney(data.repairCost)} spent` : ''}` : undefined} />
        <CardBody>
          {data.repairs.length === 0 ? <p className="text-sm text-slate-500">Never sent for repair.</p> : (
            <ol className="space-y-4 border-l border-slate-200 pl-4 dark:border-slate-700">
              {data.repairs.map((r) => (
                <li key={r.id} className="relative text-sm">
                  <span className="absolute -left-[21px] top-1.5 h-2.5 w-2.5 rounded-full bg-amber-500" aria-hidden />
                  <p className="flex flex-wrap items-center gap-2 font-medium text-slate-900 dark:text-slate-100">
                    {r.issue} <RepairStateBadge repair={r} />
                  </p>
                  <p className="text-slate-500">
                    {formatDate(r.sentDate)} – {r.returnedDate ? formatDate(r.returnedDate) : 'now'} ({repairTook(r, localToday())})
                    {r.vendor && <> · {r.vendor}</>}
                    {r.cost != null && <> · <span className="tabular-nums">{formatMoney(r.cost)}</span></>}
                  </p>
                  {r.returnNotes && <p className="text-slate-600 dark:text-slate-300">Done: {r.returnNotes}</p>}
                </li>
              ))}
            </ol>
          )}
        </CardBody>
      </Card>

      <AssetFormModal open={dialog === 'edit'} onOpenChange={close} editing={a} />
      <AssignAssetModal asset={a} open={dialog === 'assign'} onOpenChange={close} />
      <ReturnAssetModal asset={a} open={dialog === 'return'} onOpenChange={close} />
      <SendToRepairModal asset={a} open={dialog === 'repair'} onOpenChange={close} earliest={lastBack} />
      <RepairedModal asset={a} open={dialog === 'repaired'} onOpenChange={close} repair={openRepair} />
      <ConfirmModal open={dialog === 'retire'} onOpenChange={close} title={`Retire ${a.assetTag}?`} danger confirmLabel="Retire"
        description={`It stays in the list with its history but can no longer be assigned.${openRepair ? ' Its open repair is closed as written off.' : ''} This cannot be undone.`}
        onConfirm={retire} />
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  if (!isUuid(id)) return <LinkOutOfDate listHref="/app/assets" listLabel="Assets" />;
  return <RequirePermission permission={Permissions.AssetsView}><AssetDetail id={id} /></RequirePermission>;
}
