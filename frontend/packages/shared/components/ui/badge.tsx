import type { ReactNode } from 'react';
import { cn } from '../../lib/utils';

const tones = {
  neutral: 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-300',
  success: 'bg-emerald-50 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300',
  warning: 'bg-amber-50 text-amber-800 dark:bg-amber-950 dark:text-amber-300',
  danger: 'bg-red-50 text-red-700 dark:bg-red-950 dark:text-red-300',
  info: 'bg-brand-50 text-brand-700 dark:bg-brand-950 dark:text-brand-300',
} as const;

export type BadgeTone = keyof typeof tones;

export function Badge({ tone = 'neutral', children, className }: { tone?: BadgeTone; children: ReactNode; className?: string }) {
  return <span className={cn('inline-flex items-center rounded-md px-2 py-0.5 text-xs font-medium', tones[tone], className)}>{children}</span>;
}

/** Colour for tenant and subscription statuses. */
export function statusTone(status: string | null | undefined): BadgeTone {
  switch (status) {
    case 'Active': return 'success';
    case 'Trial': return 'info';
    case 'PastDue': case 'Provisioning': return 'warning';
    case 'Suspended': case 'Cancelled': case 'Expired': return 'danger';
    default: return 'neutral';
  }
}
