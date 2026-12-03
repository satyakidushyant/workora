'use client';

import { CheckCircle2, Info, TriangleAlert, X, XCircle } from 'lucide-react';
import { useToastStore } from '../../store/toast.store';
import { cn } from '../../lib/utils';

const icons = { success: CheckCircle2, info: Info, warning: TriangleAlert, error: XCircle };
const colors = { success: 'text-emerald-600', info: 'text-brand-600', warning: 'text-amber-600', error: 'text-red-600' };

export function Toaster() {
  const { toasts, dismiss } = useToastStore();
  return (
    <div aria-live="polite" className="pointer-events-none fixed bottom-4 right-4 z-[60] flex w-full max-w-sm flex-col gap-2">
      {toasts.map((t) => {
        const Icon = icons[t.tone];
        return (
          <div key={t.id} role={t.tone === 'error' ? 'alert' : 'status'} className="pointer-events-auto flex gap-3 rounded-lg border border-slate-200 bg-white p-4 shadow-lg dark:border-slate-700 dark:bg-slate-900">
            <Icon className={cn('mt-0.5 h-5 w-5 shrink-0', colors[t.tone])} />
            <div className="flex-1 text-sm">
              <p className="font-medium text-slate-900 dark:text-slate-100">{t.title}</p>
              {t.description && <p className="mt-0.5 text-slate-500">{t.description}</p>}
            </div>
            <button onClick={() => dismiss(t.id)} aria-label="Dismiss" className="text-slate-400 hover:text-slate-600"><X className="h-4 w-4" /></button>
          </div>
        );
      })}
    </div>
  );
}
