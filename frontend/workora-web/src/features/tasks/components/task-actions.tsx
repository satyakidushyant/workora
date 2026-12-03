'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Ban, Check, Pause, Pencil, Play, RotateCcw, Send, Undo2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshTasks } from '../hooks/useTasks';
import { sendBackSchema, type SendBackForm } from '../schemas/task.schema';
import { tasksService as svc } from '../services/tasks.service';
import type { Task, TaskMove } from '../types';
import { TaskFormModal } from './task-form-modal';
import { TaskMessages } from '@/features/tasks/messages';

const done: Record<TaskMove, string> = {
  start: TaskMessages.Started, pause: TaskMessages.MovedBackToToDo, submit: TaskMessages.HandedInForReview, complete: TaskMessages.MarkedDone,
  'send-back': TaskMessages.SentBack, reopen: TaskMessages.Reopened, cancel: TaskMessages.TaskCancelled,
};

/** The buttons for what the signed-in user may do with the task now. */
export function TaskActionButtons({ task }: { task: Task }) {
  const refresh = useRefreshTasks();
  const [busy, setBusy] = useState<TaskMove | null>(null);
  const [dialog, setDialog] = useState<'edit' | 'send-back' | 'cancel' | null>(null);
  const a = task.actions;
  const close = (v: boolean) => !v && setDialog(null);

  const move = async (m: TaskMove) => {
    setBusy(m);
    try {
      await svc.move(task.id, m);
      toast.success(done[m]);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    } finally {
      setBusy(null);
    }
  };
  const run = (m: TaskMove) => () => { move(m).catch(() => {}); };

  return (
    <div className="flex flex-wrap gap-2">
      {a.start && <Button loading={busy === 'start'} onClick={run('start')}><Play className="h-4 w-4" aria-hidden /> Start</Button>}
      {a.submit && <Button loading={busy === 'submit'} onClick={run('submit')}><Send className="h-4 w-4" aria-hidden /> Hand in for review</Button>}
      {a.complete && <Button loading={busy === 'complete'} onClick={run('complete')}><Check className="h-4 w-4" aria-hidden /> Mark done</Button>}
      {a.sendBack && <Button variant="secondary" onClick={() => setDialog('send-back')}><Undo2 className="h-4 w-4" aria-hidden /> Send back</Button>}
      {a.pause && <Button variant="secondary" loading={busy === 'pause'} onClick={run('pause')}><Pause className="h-4 w-4" aria-hidden /> Back to to do</Button>}
      {a.reopen && <Button variant="secondary" loading={busy === 'reopen'} onClick={run('reopen')}><RotateCcw className="h-4 w-4" aria-hidden /> Reopen</Button>}
      {a.edit && <Button variant="secondary" onClick={() => setDialog('edit')}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>}
      {a.cancel && <Button variant="secondary" onClick={() => setDialog('cancel')}><Ban className="h-4 w-4" aria-hidden /> Cancel task</Button>}

      <TaskFormModal open={dialog === 'edit'} onOpenChange={close} editing={task} />
      <SendBackModal task={task} open={dialog === 'send-back'} onOpenChange={close} />
      <ConfirmModal open={dialog === 'cancel'} onOpenChange={close} title="Cancel this task?" danger confirmLabel="Cancel task"
        description="It stays in the list as cancelled, with its comments. Nobody can work on it after this."
        onConfirm={() => move('cancel')} />
    </div>
  );
}

function SendBackModal({ task, open, onOpenChange }: { task: Task; open: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshTasks();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<SendBackForm>({ resolver: zodResolver(sendBackSchema) });

  useEffect(() => { if (open) { reset({ comment: '' }); setFormError(null); } }, [open, reset]);

  const onSubmit = async (v: SendBackForm) => {
    setFormError(null);
    try {
      await svc.move(task.id, 'send-back', v.comment);
      toast.success(TaskMessages.SentBack);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['comment']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Send back" description={`${task.assigneeName} will see this and carry on with the task.`}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="send-back" loading={isSubmitting}>Send back</Button>
      </>}>
      <form id="send-back" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="What still needs doing" htmlFor="sb-comment" error={errors.comment?.message}>
          <Textarea id="sb-comment" rows={3} autoFocus aria-invalid={!!errors.comment} {...register('comment')} />
        </Field>
      </form>
    </Modal>
  );
}
