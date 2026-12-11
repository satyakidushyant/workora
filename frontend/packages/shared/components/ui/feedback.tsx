import { AlertTriangle, Inbox, Loader2 } from 'lucide-react';
import type { ReactNode } from 'react';
import { cn } from '../../lib/utils';

export function Spinner({ className, label = 'Loading' }: { className?: string; label?: string }) {
  return <Loader2 role="status" aria-label={label} className={cn('h-5 w-5 animate-spin text-brand-600', className)} />;
}

export function Skeleton({ className }: { className?: string }) {
  return <div className={cn('animate-pulse rounded-2xl bg-slate-900/[0.06] dark:bg-white/[0.06]', className)} />;
}

export function FullPageSpinner() {
  return (
    <div className="flex min-h-screen items-center justify-center">
      <Spinner className="h-8 w-8" />
    </div>
  );
}

export function EmptyState({ title, description, action, icon }: { title: string; description?: ReactNode; action?: ReactNode; icon?: ReactNode }) {
  return (
    <div className="flex flex-col items-center justify-center px-6 py-14 text-center">
      <div className="mb-3 text-slate-400">{icon ?? <Inbox className="h-8 w-8" />}</div>
      <p className="font-medium text-slate-900 dark:text-slate-100">{title}</p>
      {description && <p className="mt-1 max-w-sm text-sm text-slate-500">{description}</p>}
      {action && <div className="mt-4">{action}</div>}
    </div>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className="flex flex-col items-center px-6 py-12 text-center">
      <AlertTriangle className="mb-3 h-8 w-8 text-amber-500" />
      <p className="font-medium text-slate-900 dark:text-slate-100">Couldn&apos;t load this</p>
      <p className="mt-1 text-sm text-slate-500">{message}</p>
      {onRetry && <button onClick={onRetry} className="mt-4 text-sm font-medium text-brand-600 hover:underline">Try again</button>}
    </div>
  );
}

export function Alert({ tone = 'warning', title, children, action }: { tone?: 'warning' | 'danger' | 'info' | 'success'; title: string; children?: ReactNode; action?: ReactNode }) {
  const styles = {
    warning: 'border-amber-200 bg-amber-50/80 text-amber-900 dark:border-amber-900 dark:bg-amber-950 dark:text-amber-200',
    danger: 'border-red-200 bg-red-50/80 text-red-900 dark:border-red-900 dark:bg-red-950 dark:text-red-200',
    info: 'border-brand-200 bg-brand-50 text-slate-900 dark:border-brand-900 dark:bg-brand-950 dark:text-brand-200',
    success: 'border-emerald-200 bg-emerald-50/80 text-emerald-900 dark:border-emerald-900 dark:bg-emerald-950 dark:text-emerald-200',
  }[tone];
  return (
    <div role="alert" className={cn('flex flex-wrap items-center justify-between gap-3 rounded-2xl border px-4 py-3 text-sm backdrop-blur-md', styles)}>
      <div>
        <p className="font-medium">{title}</p>
        {children && <div className="mt-0.5 opacity-90">{children}</div>}
      </div>
      {action}
    </div>
  );
}
