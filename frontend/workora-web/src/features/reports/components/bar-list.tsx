import { barPercent } from '../format';

export interface BarItem {
  label: string;
  value: number;
  /** The value as shown; defaults to the number. */
  display?: string;
  /** Extra detail in the row's tooltip. */
  hint?: string;
}

/**
 * Horizontal bars, one hue, sorted as given: label, bar, value. The values are printed, so the list doubles as the table.
 */
export function BarList({ items, emptyText = 'Nothing to show.' }: { items: BarItem[]; emptyText?: string }) {
  if (items.length === 0) return <p className="text-sm text-slate-500">{emptyText}</p>;
  const max = Math.max(...items.map((i) => i.value));
  return (
    <ul className="space-y-2.5">
      {items.map((i) => {
        const shown = i.display ?? new Intl.NumberFormat('en-IN').format(i.value);
        return (
          <li key={i.label} title={i.hint ? `${i.label}: ${shown} · ${i.hint}` : `${i.label}: ${shown}`}
            className="grid grid-cols-[minmax(0,9rem)_1fr_auto] items-center gap-3 text-sm">
            <span className="truncate text-slate-700 dark:text-slate-300">{i.label}</span>
            <span className="h-2.5 rounded-sm bg-slate-100 dark:bg-slate-800" aria-hidden>
              <span className="block h-full rounded-r bg-brand-500 dark:bg-brand-400" style={{ width: `${barPercent(i.value, max)}%` }} />
            </span>
            <span className="text-right font-medium tabular-nums text-slate-900 dark:text-slate-100">{shown}</span>
          </li>
        );
      })}
    </ul>
  );
}
