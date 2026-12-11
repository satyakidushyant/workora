import { useId } from 'react';
import { cn } from '../../lib/utils';

/** The Workora mark: a honey hexagon (a honeycomb cell) with a rounded charcoal W. */
export function LogoMark({ className }: { className?: string }) {
  const id = useId();
  return (
    <svg viewBox="0 0 100 100" aria-hidden className={cn('shrink-0', className)}>
      <defs>
        <linearGradient id={id} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="#FBE68F" />
          <stop offset="1" stopColor="#E6B422" />
        </linearGradient>
      </defs>
      <path d="M50 9 L85.5 29.5 L85.5 70.5 L50 91 L14.5 70.5 L14.5 29.5 Z" fill={`url(#${id})`} stroke={`url(#${id})`} strokeWidth="9" strokeLinejoin="round" />
      <path d="M26 35 L38 67 L50 43 L62 67 L74 35" fill="none" stroke="#26262A" strokeWidth="10.5" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}

/** The mark with the name; `suffix` adds a word such as "Admin" in honey. */
export function Logo({ suffix, size = 'md', className }: { suffix?: string; size?: 'md' | 'lg'; className?: string }) {
  return (
    <span className={cn('inline-flex items-center', size === 'lg' ? 'gap-3' : 'gap-2', className)}>
      <LogoMark className={size === 'lg' ? 'h-12 w-12' : 'h-9 w-9'} />
      <span className={cn('font-semibold tracking-tight text-slate-900 dark:text-slate-50', size === 'lg' ? 'text-3xl' : 'text-xl')}>
        Workora{suffix && <span className="font-medium text-[#B08A12] dark:text-honey"> {suffix}</span>}
      </span>
    </span>
  );
}
