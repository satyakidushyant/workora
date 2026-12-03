import { forwardRef, type InputHTMLAttributes, type ReactNode } from 'react';
import { cn } from '../../lib/utils';

export const Checkbox = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement> & { label: ReactNode; hint?: ReactNode }>(
  ({ label, hint, className, id, ...props }, ref) => (
    <label htmlFor={id} className={cn('flex cursor-pointer items-start gap-2.5 text-sm has-[:disabled]:cursor-not-allowed has-[:disabled]:opacity-60', className)}>
      <input ref={ref} id={id} type="checkbox" className="mt-0.5 h-4 w-4 rounded border-slate-300 text-brand-600 accent-brand-600" {...props} />
      <span>
        <span className="text-slate-800 dark:text-slate-200">{label}</span>
        {hint && <span className="block text-xs text-slate-500">{hint}</span>}
      </span>
    </label>
  ),
);
Checkbox.displayName = 'Checkbox';
