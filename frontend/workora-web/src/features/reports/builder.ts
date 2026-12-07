import type { BuilderColumn, BuilderColumnType, BuilderDataset, BuilderFilterOp, ReportDefinition } from './types';

/** The operators a column type takes, as the API checks them. */
export function opsFor(type: BuilderColumnType): { value: BuilderFilterOp; label: string }[] {
  if (type === 'text') return [{ value: 'is', label: 'is' }, { value: 'isNot', label: 'is not' }, { value: 'contains', label: 'contains' }];
  if (type === 'date') return [{ value: 'is', label: 'on' }, { value: 'isNot', label: 'not on' }, { value: 'gt', label: 'after' }, { value: 'lt', label: 'before' }];
  return [{ value: 'is', label: '=' }, { value: 'isNot', label: '≠' }, { value: 'gt', label: '>' }, { value: 'lt', label: '<' }];
}

/** The first and last day of the month `today` (yyyy-MM-dd) is in. */
export function monthOf(today: string): { from: string; to: string } {
  const [y, m] = today.split('-').map(Number) as [number, number];
  const last = new Date(Date.UTC(y, m, 0)).getUTCDate();
  return { from: `${today.slice(0, 7)}-01`, to: `${today.slice(0, 7)}-${String(last).padStart(2, '0')}` };
}

/** A new report on a data set: its usual columns, this month when it has dates, no filters. */
export function startDefinition(dataset: BuilderDataset, today: string): ReportDefinition {
  const month = monthOf(today);
  return {
    dataset: dataset.key,
    columns: dataset.columns.filter((c) => c.isDefault).map((c) => c.key),
    filters: [],
    from: dataset.hasDates ? month.from : null,
    to: dataset.hasDates ? month.to : null,
    groupBy: null,
    sortBy: null,
    sortDescending: false,
  };
}

/** The result's columns, as the server lays them out: the chosen ones, or the group, Rows and the totals of the chosen numbers. */
export function outputColumns(d: ReportDefinition, dataset: BuilderDataset): BuilderColumn[] {
  const chosen = d.columns.map((k) => dataset.columns.find((c) => c.key === k)).filter((c): c is BuilderColumn => !!c);
  const group = d.groupBy ? dataset.columns.find((c) => c.key === d.groupBy) : undefined;
  if (!group) return chosen;
  return [
    group,
    { key: 'rows', label: 'Rows', type: 'number' },
    ...chosen.filter((c) => c.type === 'number' && c.key !== group.key).map((c) => ({ key: c.key, label: `Total ${c.label.toLowerCase()}`, type: 'number' as const })),
  ];
}

/** Turns a column on or off, keeping the data set's order, and drops a sort that no longer shows. */
export function toggleColumn(d: ReportDefinition, dataset: BuilderDataset, key: string, on: boolean): ReportDefinition {
  const set = new Set(d.columns);
  if (on) set.add(key); else set.delete(key);
  const next = { ...d, columns: dataset.columns.map((c) => c.key).filter((k) => set.has(k)) };
  return keepSort(next, dataset);
}

/** Drops the sort when its column is no longer in the result. */
export function keepSort(d: ReportDefinition, dataset: BuilderDataset): ReportDefinition {
  return d.sortBy && !outputColumns(d, dataset).some((c) => c.key === d.sortBy) ? { ...d, sortBy: null, sortDescending: false } : d;
}

/** The definition to send: filters without a column left out. */
export function toSend(d: ReportDefinition, dataset: BuilderDataset): ReportDefinition {
  return {
    ...d,
    filters: d.filters.filter((f) => f.column),
    from: dataset.hasDates ? d.from : null,
    to: dataset.hasDates ? d.to : null,
  };
}

const numberFormat = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 });
const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

/** A cell as shown: numbers grouped the Indian way, dates as 03 Nov 2026, blanks as a dash. */
export function cellText(value: unknown, type: BuilderColumnType): string {
  if (value == null || value === '') return '—';
  if (type === 'number' && typeof value === 'number') return numberFormat.format(value);
  if (type === 'date' && typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value)) {
    return `${value.slice(8, 10)} ${months[Number(value.slice(5, 7)) - 1]} ${value.slice(0, 4)}`;
  }
  return String(value);
}

/** "Showing 200 of 1,234 rows." or "3 rows." */
export function rowsText(shown: number, total: number): string {
  if (total === 0) return 'No rows match.';
  if (shown < total) return `Showing ${numberFormat.format(shown)} of ${numberFormat.format(total)} rows. The Excel file has them all.`;
  return `${numberFormat.format(total)} row${total === 1 ? '' : 's'}.`;
}
