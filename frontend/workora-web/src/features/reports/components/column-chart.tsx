import { barPercent } from '../format';

export interface Column {
  key: string;
  /** The axis label under the column. */
  label: string;
  value: number;
  /** The tooltip: what the column is and its figures. */
  tooltip: string;
}

/**
 * Vertical columns, one hue, on a single baseline, with a tooltip on hover or focus. Labels under every column;
 * the figures themselves are in the tooltip and in the table beside the chart.
 */
export function ColumnChart({ columns, label, height = 160 }: { columns: Column[]; label: string; height?: number }) {
  const max = Math.max(0, ...columns.map((c) => c.value));
  return (
    <figure aria-label={label}>
      <div className="flex items-end gap-1.5 border-b border-slate-200 dark:border-slate-700" style={{ height }}>
        {columns.map((c) => (
          <div key={c.key} tabIndex={0} aria-label={c.tooltip}
            className="group relative flex h-full flex-1 items-end justify-center rounded-sm outline-none focus-visible:ring-2 focus-visible:ring-brand-500">
            <span className="block w-full max-w-10 rounded-t bg-brand-500 transition-colors group-hover:bg-brand-600 dark:bg-brand-400"
              style={{ height: `${barPercent(c.value, max)}%` }} />
            <span role="tooltip"
              className="pointer-events-none absolute bottom-full z-10 mb-1 hidden whitespace-nowrap rounded-md bg-slate-900 px-2 py-1 text-xs text-white shadow group-hover:block group-focus-visible:block dark:bg-slate-100 dark:text-slate-900">
              {c.tooltip}
            </span>
          </div>
        ))}
      </div>
      <div className="mt-1.5 flex gap-1.5">
        {columns.map((c) => <span key={c.key} className="flex-1 truncate text-center text-[11px] text-slate-500">{c.label}</span>)}
      </div>
    </figure>
  );
}
