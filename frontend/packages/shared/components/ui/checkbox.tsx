import { Check } from 'lucide-react';
import { forwardRef, type InputHTMLAttributes, type ReactNode } from 'react';
import { cn } from '../../lib/utils';

export const Checkbox = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement> & { label: ReactNode; hint?: ReactNode }>(
  ({ label, hint, className, id, ...props }, ref) => (
    <label htmlFor={id} className={cn('flex cursor-pointer items-start gap-2.5 text-sm has-[:disabled]:cursor-not-allowed has-[:disabled]:opacity-60', className)}>
      <span className="relative mt-0.5 flex h-[18px] w-[18px] shrink-0">
        <input ref={ref} id={id} type="checkbox" className="peer absolute inset-0 h-full w-full cursor-pointer opacity-0 disabled:cursor-not-allowed" {...props} />
        <span className="pointer-events-none flex h-full w-full items-center justify-center rounded-md border border-slate-300 bg-white/70 text-transparent shadow-[inset_0_1px_2px_rgba(30,30,45,0.08)] transition-colors peer-checked:border-brand-600 peer-checked:bg-brand-600 peer-checked:text-white peer-focus-visible:ring-2 peer-focus-visible:ring-brand-400/50 dark:border-white/20 dark:bg-white/5 dark:peer-checked:text-slate-900">
          <Check className="h-3 w-3" strokeWidth={3} />
        </span>
      </span>
      <span>
        <span className="text-slate-800 dark:text-slate-200">{label}</span>
        {hint && <span className="block text-xs text-slate-500">{hint}</span>}
      </span>
    </label>
  ),
);
Checkbox.displayName = 'Checkbox';
