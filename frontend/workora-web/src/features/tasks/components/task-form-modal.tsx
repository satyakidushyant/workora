'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { localToday, shiftDate } from '@/lib/dates';
import { useRefreshTasks } from '../hooks/useTasks';
import { taskSchema, type TaskForm } from '../schemas/task.schema';
import { tasksService as svc } from '../services/tasks.service';
import { TaskPriority, type Task, type TaskDetail, type TaskPriorityCode } from '../types';
import { TaskMessages } from '@/features/tasks/messages';

const fields = ['title', 'description', 'priority', 'dueDate', 'assigneeId'] as const;

/**
 * New task or edit one. People who may give tasks to others (managers, HR) choose who does it;
 * everyone else adds tasks for themselves.
 */
export function TaskFormModal({ open, onOpenChange, editing, forSelf, onSaved }: {
  open: boolean;
  onOpenChange: (v: boolean) => void;
  editing?: Task;
  /** Hide the employee choice: the task is for the signed-in user. */
  forSelf?: boolean;
  onSaved?: (d: TaskDetail) => void;
}) {
  const refresh = useRefreshTasks();
  const canAssign = useHasPermission(Permissions.TasksCreate) && !forSelf && !(editing?.isSelfTask);
  const [formError, setFormError] = useState<string | null>(null);
  const { control, register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<TaskForm>({ resolver: zodResolver(taskSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? { title: editing.title, description: editing.description ?? '', priority: editing.priority, dueDate: editing.dueDate, assigneeId: editing.assigneeId }
      : { title: '', description: '', priority: 2, dueDate: shiftDate(localToday(), 7), assigneeId: undefined });
  }, [open, editing, reset]);

  const onSubmit = async (v: TaskForm) => {
    setFormError(null);
    const input = { ...v, priority: v.priority as TaskPriorityCode, assigneeId: canAssign ? v.assigneeId ?? null : null };
    try {
      const d = editing ? await svc.update(editing.id, input) : await svc.create(input);
      toast.success(editing ? TaskMessages.TaskSaved : TaskMessages.TaskAdded);
      await refresh();
      onOpenChange(false);
      onSaved?.(d);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={editing ? 'Edit task' : 'New task'}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button type="submit" form="task-form" loading={isSubmitting}>{editing ? 'Save' : 'Add task'}</Button>
      </>}>
      <form id="task-form" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Title" htmlFor="tf-title" error={errors.title?.message}>
          <Input id="tf-title" autoFocus aria-invalid={!!errors.title} {...register('title')} />
        </Field>
        <Field label="Details" htmlFor="tf-desc" error={errors.description?.message}>
          <Textarea id="tf-desc" rows={3} aria-invalid={!!errors.description} {...register('description')} />
        </Field>
        {canAssign && (
          <Field label="Who does it" htmlFor="tf-emp" error={errors.assigneeId?.message}
            hint={editing ? 'Giving it to someone else starts it again from To do.' : 'Leave empty to keep it for yourself. Managers can choose the people who report to them.'}>
            <Controller control={control} name="assigneeId" render={({ field }) => (
              <EmployeePicker id="tf-emp" value={field.value ?? null} onChange={(v) => field.onChange(v ?? undefined)} invalid={!!errors.assigneeId} />
            )} />
          </Field>
        )}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Due" htmlFor="tf-due" error={errors.dueDate?.message}>
            <Input id="tf-due" type="date" min={editing ? undefined : localToday()} aria-invalid={!!errors.dueDate} {...register('dueDate')} />
          </Field>
          <Field label="Priority" htmlFor="tf-prio" error={errors.priority?.message}>
            <Select id="tf-prio" {...register('priority', { valueAsNumber: true })}>
              {Object.entries(TaskPriority).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
        </div>
      </form>
    </Modal>
  );
}
