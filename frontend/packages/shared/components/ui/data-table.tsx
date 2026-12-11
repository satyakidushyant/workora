import { ChevronLeft, ChevronRight } from 'lucide-react';
import type { ReactNode } from 'react';
import { cn, formatNumber } from '../../lib/utils';
import { Button } from './button';
import { EmptyState, ErrorState, Skeleton } from './feedback';

export interface Column<T> {
  key: string;
  header: string;
  cell: (row: T) => ReactNode;
  className?: string;
}

/** Small headless table for server-paged lists. */
export function DataTable<T>({ columns, rows, rowKey, loading, error, onRetry, empty, onRowClick, rowClassName }: {
  columns: Column<T>[];
  rows: T[] | undefined;
  rowKey: (row: T) => string;
  loading?: boolean;
  error?: string | null;
  onRetry?: () => void;
  empty?: ReactNode;
  onRowClick?: (row: T) => void;
  /** Extra classes for a row, e.g. to highlight overdue items. */
  rowClassName?: (row: T) => string | undefined;
}) {
  if (error) return <ErrorState message={error} onRetry={onRetry} />;
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-left text-sm">
        <thead>
          <tr className="border-b border-slate-900/5 text-xs text-slate-500 dark:border-white/5">
            {columns.map((c) => <th key={c.key} scope="col" className={cn('px-6 py-3.5 font-normal', c.className)}>{c.header}</th>)}
          </tr>
        </thead>
        <tbody>
          {loading && !rows
            ? Array.from({ length: 5 }, (_, i) => (
                <tr key={i} className="border-b border-slate-900/5 dark:border-white/5">
                  {columns.map((c) => <td key={c.key} className="px-6 py-3.5"><Skeleton className="h-4 w-full max-w-40" /></td>)}
                </tr>
              ))
            : rows?.map((row) => (
                <tr
                  key={rowKey(row)}
                  onClick={onRowClick ? () => onRowClick(row) : undefined}
                  className={cn('border-b border-dashed border-slate-900/10 last:border-0 dark:border-white/10', onRowClick && 'cursor-pointer hover:bg-brand-50/70 dark:hover:bg-white/5', rowClassName?.(row))}
                >
                  {columns.map((c) => <td key={c.key} className={cn('px-6 py-3.5 text-slate-700 dark:text-slate-300', c.className)}>{c.cell(row)}</td>)}
                </tr>
              ))}
        </tbody>
      </table>
      {!loading && rows?.length === 0 && (empty ?? <EmptyState title="Nothing here yet" />)}
    </div>
  );
}

export function Pagination({ page, pageSize, total, onPage }: { page: number; pageSize: number; total: number; onPage: (page: number) => void }) {
  const pages = Math.max(1, Math.ceil(total / pageSize));
  if (total === 0) return null;
  const from = (page - 1) * pageSize + 1;
  const to = Math.min(total, page * pageSize);
  return (
    <div className="flex items-center justify-between border-t border-slate-900/5 px-6 py-3 text-sm text-slate-500 dark:border-white/5">
      <span>{formatNumber(from)}–{formatNumber(to)} of {formatNumber(total)}</span>
      <div className="flex gap-1">
        <Button variant="ghost" size="icon" aria-label="Previous page" disabled={page <= 1} onClick={() => onPage(page - 1)}><ChevronLeft className="h-4 w-4" /></Button>
        <Button variant="ghost" size="icon" aria-label="Next page" disabled={page >= pages} onClick={() => onPage(page + 1)}><ChevronRight className="h-4 w-4" /></Button>
      </div>
    </div>
  );
}
