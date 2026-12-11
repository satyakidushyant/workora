import Link from 'next/link';
import { ArrowUpRight } from 'lucide-react';
import type { HTMLAttributes, ReactNode } from 'react';
import { cn } from '../../lib/utils';

/** Soft, rounded surface that sits on the warm page background. */
export const cardSurface =
  'glass rounded-3xl';

export function Card({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return <div className={cn(cardSurface, className)} {...props} />;
}

/** The dark accent card (one per screen at most): charcoal with light text. */
export function DarkCard({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return <div className={cn('glass-dark rounded-3xl text-slate-100', className)} {...props} />;
}

/** Round "open" button for the top-right corner of a card. */
export function CardArrow({ href, label }: { href: string; label: string }) {
  return (
    <Link href={href} aria-label={label} title={label}
      className="flex h-10 w-10 shrink-0 items-center justify-center glass-thin rounded-full text-slate-700 transition hover:bg-brand-300 hover:text-slate-900 dark:text-slate-200 dark:hover:bg-brand-400 dark:hover:text-slate-900">
      <ArrowUpRight className="h-4 w-4" aria-hidden />
    </Link>
  );
}

export function CardHeader({ title, description, actions }: { title: ReactNode; description?: ReactNode; actions?: ReactNode }) {
  return (
    <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-900/5 px-6 py-5 dark:border-white/5">
      <div>
        <h2 className="text-lg font-normal tracking-tight text-slate-900 dark:text-slate-100">{title}</h2>
        {description && <p className="mt-0.5 text-sm text-slate-500">{description}</p>}
      </div>
      {actions && <div className="flex items-center gap-2">{actions}</div>}
    </div>
  );
}

export function CardBody({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return <div className={cn('p-6', className)} {...props} />;
}

export function PageHeader({ title, description, actions }: { title: string; description?: ReactNode; actions?: ReactNode }) {
  return (
    <div className="mb-8 flex flex-wrap items-end justify-between gap-4">
      <div>
        <h1 className="text-3xl font-light tracking-tight text-slate-900 sm:text-4xl dark:text-slate-50">{title}</h1>
        {description && <p className="mt-1.5 text-sm text-slate-500">{description}</p>}
      </div>
      {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
    </div>
  );
}

export function Stat({ label, value, hint }: { label: string; value: ReactNode; hint?: ReactNode }) {
  return (
    <Card className="p-6">
      <p className="text-sm text-slate-500">{label}</p>
      <p className="mt-2 text-4xl font-light tracking-tight text-slate-900 tabular-nums dark:text-slate-50">{value}</p>
      {hint && <div className="mt-1.5 text-xs text-slate-500">{hint}</div>}
    </Card>
  );
}

export function DefinitionList({ items }: { items: { label: string; value: ReactNode }[] }) {
  return (
    <dl className="grid grid-cols-1 gap-x-6 gap-y-4 sm:grid-cols-2">
      {items.map((i) => (
        <div key={i.label}>
          <dt className="text-xs font-medium text-slate-500">{i.label}</dt>
          <dd className="mt-0.5 text-sm text-slate-900 dark:text-slate-100">{i.value ?? '—'}</dd>
        </div>
      ))}
    </dl>
  );
}
