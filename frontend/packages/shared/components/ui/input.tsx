'use client';

import { forwardRef, useCallback, useRef, type ForwardedRef, type InputHTMLAttributes, type LabelHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from 'react';
import { cn } from '../../lib/utils';
import { useCoarsePointer, useGlassDate, useGlassDateTime, useGlassMonth, useGlassSelect, useGlassTime } from './pickers';

/** One ref for our own use that also feeds the caller's ref (react-hook-form's register passes one). */
function useMergedRef<T>(outer: ForwardedRef<T>) {
  const inner = useRef<T | null>(null);
  const set = useCallback((el: T | null) => {
    inner.current = el;
    if (typeof outer === 'function') outer(el);
    else if (outer) outer.current = el;
  }, [outer]);
  return [inner, set] as const;
}

const control =
  'w-full rounded-xl border border-white/70 bg-white/60 px-3.5 py-2 shadow-[inset_0_1px_2px_rgba(30,30,45,0.06)] backdrop-blur-md text-sm text-slate-900 placeholder:text-slate-400 focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-400/40 disabled:bg-slate-100/80 dark:border-white/10 dark:bg-white/5 dark:text-slate-100 aria-[invalid=true]:border-red-500';

const calendar = "[&::-webkit-calendar-picker-indicator]:hidden bg-[length:16px] bg-[right_0.75rem_center] bg-no-repeat pr-9 bg-[url(\"data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%2394a3b8' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Crect x='3' y='4' width='18' height='18' rx='2'/%3E%3Cpath d='M16 2v4M8 2v4M3 10h18'/%3E%3C/svg%3E\")]";

const clock = "[&::-webkit-calendar-picker-indicator]:hidden bg-[length:16px] bg-[right_0.75rem_center] bg-no-repeat pr-9 bg-[url(\"data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%2394a3b8' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Ccircle cx='12' cy='12' r='10'/%3E%3Cpath d='M12 6v6l4 2'/%3E%3C/svg%3E\")]";

const chevron = "bg-[url(\"data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%2394a3b8' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='m6 9 6 6 6-6'/%3E%3C/svg%3E\")]";

/** A text-like field. Date, time, month and date-time fields open glass pickers on desktop; phones keep their own. */
export const Input = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(({ className, onMouseDown, onKeyDown, ...props }, ref) => {
  const [inner, setRef] = useMergedRef(ref);
  const coarse = useCoarsePointer();
  const date = props.type === 'date' && !coarse;
  const time = props.type === 'time' && !coarse;
  const month = props.type === 'month' && !coarse;
  const dateTime = props.type === 'datetime-local' && !coarse;
  const d = useGlassDate(inner, date);
  const t = useGlassTime(inner, time);
  const mo = useGlassMonth(inner, month);
  const dt = useGlassDateTime(inner, dateTime);
  const picker = date ? d : time ? t : month ? mo : dt;
  return (
    <>
      <input ref={setRef} className={cn(control, 'h-10', (date || month || dateTime) && calendar, time && clock, className)}
        onMouseDown={(e) => { onMouseDown?.(e); picker.inputProps.onMouseDown?.(e); }}
        onKeyDown={(e) => { onKeyDown?.(e); if (!e.defaultPrevented) picker.inputProps.onKeyDown?.(e); }}
        {...props} />
      {d.panel}{t.panel}{mo.panel}{dt.panel}
    </>
  );
});
Input.displayName = 'Input';

/** A drop-down. On desktop the list opens as a glass panel; phones keep the system list. Multi-line lists stay native. */
export const Select = forwardRef<HTMLSelectElement, SelectHTMLAttributes<HTMLSelectElement>>(({ className, onMouseDown, onKeyDown, ...props }, ref) => {
  const [inner, setRef] = useMergedRef(ref);
  const coarse = useCoarsePointer();
  const multi = !!props.multiple || (props.size ?? 1) > 1;
  const { triggerProps, panel } = useGlassSelect(inner, !coarse && !multi);
  return (
    <>
      <select ref={setRef} className={cn(control, !multi && 'h-10 appearance-none bg-[length:16px] bg-[right_0.75rem_center] bg-no-repeat pr-9', !multi && chevron, className)}
        onMouseDown={(e) => { onMouseDown?.(e); if (!e.defaultPrevented) triggerProps.onMouseDown?.(e); }}
        onKeyDown={(e) => { onKeyDown?.(e); if (!e.defaultPrevented) triggerProps.onKeyDown?.(e); }}
        {...props} />
      {panel}
    </>
  );
});
Select.displayName = 'Select';

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaHTMLAttributes<HTMLTextAreaElement>>(({ className, ...props }, ref) => (
  <textarea ref={ref} className={cn(control, 'min-h-20', className)} {...props} />
));
Textarea.displayName = 'Textarea';

export function Label({ className, ...props }: LabelHTMLAttributes<HTMLLabelElement>) {
  return <label className={cn('mb-1 block text-sm font-medium text-slate-700 dark:text-slate-300', className)} {...props} />;
}

/** Label + control + error message. */
export function Field({ label, htmlFor, error, hint, children, className }: {
  label: string; htmlFor: string; error?: string; hint?: string; children: ReactNode; className?: string;
}) {
  return (
    <div className={className}>
      <Label htmlFor={htmlFor}>{label}</Label>
      {children}
      {error ? <p role="alert" className="mt-1 text-xs text-red-600">{error}</p> : hint ? <p className="mt-1 text-xs text-slate-500">{hint}</p> : null}
    </div>
  );
}
