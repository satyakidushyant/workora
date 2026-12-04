import type { ReactNode } from 'react';
import { cn } from '@workora/shared/lib/utils';

/** A compact table of figures; columns after the first are right-aligned numbers. */
export function FigureTable({ headers, rows, caption }: { headers: string[]; rows: { key: string; cells: ReactNode[] }[]; caption?: string }) {
  if (rows.length === 0) return <p className="text-sm text-slate-500">Nothing to show.</p>;
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-sm">
        {caption && <caption className="sr-only">{caption}</caption>}
        <thead>
          <tr className="border-b border-slate-200 text-xs text-slate-500 dark:border-slate-800">
            {headers.map((h, i) => <th key={h} scope="col" className={cn('px-2 py-2 font-medium', i === 0 ? 'text-left' : 'text-right')}>{h}</th>)}
          </tr>
        </thead>
        <tbody>
          {rows.map((r) => (
            <tr key={r.key} className="border-b border-slate-100 last:border-0 dark:border-slate-800/60">
              {r.cells.map((c, i) => (
                <td key={i} className={cn('px-2 py-2', i === 0 ? 'text-slate-700 dark:text-slate-300' : 'text-right tabular-nums text-slate-900 dark:text-slate-100')}>{c}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
