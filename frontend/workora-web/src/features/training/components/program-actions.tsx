'use client';

import { Ban, CheckCheck, Megaphone, Pencil, UserPlus } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { TrainingMessages } from '@/features/training/messages';
import { useRefreshTraining } from '../hooks/useTraining';
import { trainingService as svc } from '../services/training.service';
import type { TrainingProgramDetail } from '../types';
import { CancelProgramModal } from './enrollment-modals';
import { NominateModal } from './nominate-modal';
import { ProgramModal } from './program-modal';

type Dialog = 'edit' | 'publish' | 'complete' | 'cancel' | 'nominate' | 'enrol' | null;

/** What the signed-in user may do with a program, as the server says. */
export function ProgramActionButtons({ detail, canManage }: { detail: TrainingProgramDetail; canManage: boolean }) {
  const refresh = useRefreshTraining();
  const [dialog, setDialog] = useState<Dialog>(null);
  const a = detail.actions;
  const p = detail.program;
  const close = (v: boolean) => !v && setDialog(null);
  if (!a.edit && !a.publish && !a.complete && !a.cancel && !a.nominate && !a.enrol) return null;

  const run = (fn: () => Promise<unknown>, message: string) => async () => {
    try {
      await fn();
      toast.success(message);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  const stillEnrolled = p.enrolled - p.completed;

  return (
    <div className="flex flex-wrap gap-2">
      {a.enrol && <Button onClick={() => setDialog('enrol')}><UserPlus className="h-4 w-4" aria-hidden /> Sign up</Button>}
      {a.publish && <Button onClick={() => setDialog('publish')}><Megaphone className="h-4 w-4" aria-hidden /> Announce</Button>}
      {a.nominate && <Button variant={a.publish ? 'secondary' : 'primary'} onClick={() => setDialog('nominate')}><UserPlus className="h-4 w-4" aria-hidden /> Nominate</Button>}
      {a.complete && <Button variant="secondary" onClick={() => setDialog('complete')}><CheckCheck className="h-4 w-4" aria-hidden /> Mark as held</Button>}
      {a.edit && <Button variant="secondary" onClick={() => setDialog('edit')}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>}
      {a.cancel && <Button variant="ghost" onClick={() => setDialog('cancel')}><Ban className="h-4 w-4" aria-hidden /> Cancel</Button>}

      <ProgramModal program={p} open={dialog === 'edit'} onOpenChange={close} />
      <NominateModal program={p} canPickDepartment={canManage} open={dialog === 'nominate'} onOpenChange={close} />
      <CancelProgramModal program={p} open={dialog === 'cancel'} onOpenChange={close} />
      <ConfirmModal open={dialog === 'publish'} onOpenChange={close} title="Announce this program?"
        description={p.allowSelfEnrol ? 'Employees see it and can sign up. Managers can nominate their reports.' : 'Managers can nominate their reports. Employees see it once they are enrolled.'}
        confirmLabel="Announce" onConfirm={run(() => svc.publish(p.id), TrainingMessages.Published)} />
      <ConfirmModal open={dialog === 'complete'} onOpenChange={close} title="Mark this program as held?"
        description={stillEnrolled > 0
          ? `${stillEnrolled} ${stillEnrolled === 1 ? 'person who is' : 'people who are'} still enrolled will be marked as completed. You can change single outcomes afterwards.`
          : 'Nobody new can join it after this.'}
        confirmLabel="Mark as held" onConfirm={run(() => svc.complete(p.id), TrainingMessages.Completed)} />
      <ConfirmModal open={dialog === 'enrol'} onOpenChange={close} title={`Sign up for ${p.title}?`}
        description="You can give up your seat until the first day."
        confirmLabel="Sign up" onConfirm={run(() => svc.enrol(p.id), TrainingMessages.SignedUp)} />
    </div>
  );
}
